using UnityEngine;
using static UnityEngine.Mathf;

// Built-in pipeline. Prepare once after finalising the lens, before it renders.
// The caller applies the effect after grading, before sights, gauges and HUD.
// The only history is one camera pose. No colour history or persistent RT.
public sealed class FlightBlur {
    readonly Camera lens;
    Material effect;
    int strength;
    bool handheld, checkedShader, ownVectors, vectors, history, pending, disposed;
    bool overloaded, previousInterior;
    float typicalFrame;
    int lastFrame = -1;
    View previous;
    const int Rooms = (1 << 27) | (1 << 28) | (1 << 29);
    static readonly int idX = Shader.PropertyToID("_PreviousU");
    static readonly int idY = Shader.PropertyToID("_PreviousV");
    static readonly int idZ = Shader.PropertyToID("_PreviousW");
    static readonly int idSea = Shader.PropertyToID("_SeaPlane");
    static readonly int idDepth = Shader.PropertyToID("_ReadDepth");
    static readonly int idShutter = Shader.PropertyToID("_Shutter");

    // Perspective rays use positive eye Z and bottom-up viewport coordinates.
    // Project in a camera-relative frame to keep precision on the 400 km route.
    struct View {
        public Vector3 position, right, up, front;
        public float sx, sy, cx, cy, near, far;
        public int width, height;
        public View(Camera c) {
            var t = c.transform;
            position = t.position;
            right = t.right;
            up = t.up;
            front = t.forward;
            var p = c.projectionMatrix;
            sx = p.m00 * .5f;
            sy = p.m11 * .5f;
            cx = .5f - p.m02 * .5f;
            cy = .5f - p.m12 * .5f;
            near = c.nearClipPlane;
            far = c.farClipPlane;
            width = c.pixelWidth;
            height = c.pixelHeight;
        }
        public bool Valid => sx > .001f && sy > .001f && near > 0 && far > near && width > 1 && height > 1;
    }

    public FlightBlur(Camera lens) {
        this.lens = lens;
    }

    public void Configure(int strength, bool handheld) {
        strength = Clamp(strength, 0, 2);
        if (this.strength == strength && this.handheld == handheld) return;
        this.strength = strength;
        this.handheld = handheld;
        Reset();
    }

    // We own only the motion-vector bit we added. Keep the original Depth
    // pass for the lens effect even on frames without blur.
    void StopVectors() {
        if (ownVectors && lens) lens.depthTextureMode &= ~DepthTextureMode.MotionVectors;
        ownVectors = false;
    }

    public void Reset() {
        StopVectors();
        history = pending = overloaded = false;
        typicalFrame = 0;
        lastFrame = -1;
    }

    bool Available() {
        if (!checkedShader) {
            checkedShader = true;
            var shader = Resources.Load<Shader>("Shaders/FlightBlur");
            if (shader && shader.isSupported)
                effect = new Material(shader) {name = "Shutter", hideFlags = HideFlags.HideAndDontSave};
        }
        return effect;
    }

    static Vector4 Coefficients(Vector3 axis, Vector3 x, Vector3 y, Vector3 origin, Vector3 translation) {
        return new Vector4(Vector3.Dot(axis,x), Vector3.Dot(axis,y),
                           Vector3.Dot(axis,origin), Vector3.Dot(axis,translation));
    }

    // dt is unscaled wall time between displayed frames, in seconds.
    // A returned false requires no intermediate texture or post pass.
    public bool Prepare(bool allowed, bool interior, float dt, int phoneLoad) {
        if (disposed || strength == 0) return false;
        if (!allowed || !lens || lens.orthographic || (lens.cullingMask & ~Rooms) == 0 ||
            !(dt > 0 && dt <= .110f) || !Available()) {
            Reset();
            return false;
        }

        var current = new View(lens);
        if (!current.Valid) {
            Reset();
            return false;
        }
        phoneLoad = Clamp(phoneLoad,0,3);
        float attenuation = 1;
        int pairs = strength == 2 ? 6 : 3;
        if (handheld) {
            typicalFrame = typicalFrame == 0 ? dt : Lerp(typicalFrame,dt,1-Exp(-dt*4));
            if (phoneLoad >= 3 || typicalFrame >= .051f) overloaded = true;
            else if (phoneLoad < 3 && typicalFrame < .038f) overloaded = false;
            if (overloaded || dt > .065f) {
                history = pending = false;
                return false;
            }
            attenuation = (phoneLoad == 2 ? .49f : phoneLoad == 1 ? .72f : .91f)
                        * (1 - .77f * InverseLerp(.034f,.051f,typicalFrame));
            pairs = strength == 2 && phoneLoad == 0 && typicalFrame < .0345f ? 2 : 1;
        }

        var mode = lens.depthTextureMode;
        bool native = !handheld && SystemInfo.supportsMotionVectors;
        if (!native && ownVectors) {
            StopVectors();
            mode = lens.depthTextureMode;
        }
        bool warm = native && (mode & DepthTextureMode.MotionVectors) == 0;
        if (warm) {
            mode |= DepthTextureMode.MotionVectors;
            ownVectors = true;
        }
        mode |= DepthTextureMode.Depth;
        if (mode != lens.depthTextureMode) lens.depthTextureMode = mode;

        int frame = Time.frameCount;
        var old = previous;
        bool cut = !history || pending || lastFrame + 1 != frame || warm ||
                   vectors != native || previousInterior != interior;
        lastFrame = frame;
        previousInterior = interior;
        previous = current;
        vectors = native;
        history = true;
        pending = false;
        if (cut) return false;

        Vector3 shift = current.position - old.position;
        float look = Max((current.front - old.front).magnitude, (current.up - old.up).magnitude);
        float zoom = Max(Abs(current.sx / old.sx - 1),Abs(current.sy / old.sy - 1));
        float offset = Max(Abs(current.cx - old.cx),Abs(current.cy - old.cy));
        float distance = shift.magnitude;
        // Detect cuts even if the caller has not changed its camera-mode ID.
        if (current.width != old.width || current.height != old.height ||
            Abs(current.near-old.near) > .002f || Abs(current.far-old.far) > .01f*old.far ||
            distance > Max(14,790*dt) || look > Min(.36f,.083f+dt*9) ||
            zoom > .099f || offset > .035f) return false;
        // A stationary camera still sees moving aircraft on desktop.
        if (!native && distance < .0001f && look < .00001f && zoom+offset < .00001f) return false;

        Vector3 x = current.right/current.sx;
        Vector3 y = current.up/current.sy;
        Vector3 p = current.front - x*current.cx - y*current.cy;
        effect.SetVector(idX,Coefficients(old.right*old.sx+old.front*old.cx,x,y,p,shift));
        effect.SetVector(idY,Coefficients(old.up*old.sy+old.front*old.cy,x,y,p,shift));
        effect.SetVector(idZ,Coefficients(old.front,x,y,p,shift));

        // The transparent ocean and the sky are missing from the camera depth
        // prepass. Water follows a stationary mean plane. Sky gets rotation only.
        float sea = current.position.y > .2f ? -1f/Max(.5f,current.position.y) : 0;
        effect.SetVector(idSea,new Vector4(x.y*sea,y.y*sea,p.y*sea,0));
        // A depth-only chase view cannot identify the aircraft following
        // the camera. Ease in across its likely range to keep the tail sharp.
        float protect = interior ? 7.5f : native ? .48f : 10f;
        effect.SetVector(idDepth,new Vector4(1/current.near,1/current.far,1/protect,1/(protect*(interior?2.2f:3f))));

        // Fixed shutter times keep streaks in screen units across 30, 60 and
        // 90 Hz. A second bound limits fast pans regardless of the refresh rate.
        float seconds = strength == 2 ? 1f/80 : 1f/156;
        float span = strength == 2 ? .023f : .0125f;
        float cap = handheld ? (pairs == 1 ? 5.5f : 9f) : (strength == 2 ? 29f : 15f);
        float pan = 1 - .53f*InverseLerp(.064f,.27f,look);
        effect.SetVector(idShutter,new Vector4(seconds*attenuation*pan/Max(.002f,dt),span,cap,pairs));
        pending = true;
        return true;
    }

    public void Render(RenderTexture source, RenderTexture target) {
        bool valid = pending && lastFrame == Time.frameCount && effect && !disposed;
        pending = false;
        if (!source || source == target) return;
        if (valid) Graphics.Blit(source,target,effect,vectors ? 0 : 1);
        else Graphics.Blit(source,target);
    }

    public void Dispose() {
        if (disposed) return;
        Reset();
        disposed = true;
        if (effect) Object.Destroy(effect);
        effect = null;
    }
}
