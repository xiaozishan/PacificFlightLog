const puppeteer=require('puppeteer-core');
async function browser(){
 const b=await puppeteer.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--enable-gpu','--ignore-gpu-blocklist','--use-angle=d3d11','--disable-background-timer-throttling','--disable-renderer-backgrounding','--disable-features=CalculateNativeWinOcclusion','--disable-gpu-vsync','--disable-frame-rate-limit','--force_high_performance_gpu'],protocolTimeout:120000});
 const p=await b.newPage(); p.on('console',e=>console.log(e.text().slice(0,3000)));p.on('pageerror',e=>console.error(e.stack));p.setDefaultTimeout(60000);
 await p.setViewport({width:1440,height:810,deviceScaleFactor:1});
 console.log(await p.evaluate(()=>{const c=document.createElement('canvas').getContext('webgl2',{powerPreference:'high-performance'});if(!c)return 'No WebGL';return c.getParameter(c.getExtension('WEBGL_debug_renderer_info').UNMASKED_RENDERER_WEBGL)}));return {p,b}
}
module.exports=browser
if(require.main===module)browser().then(({b})=>b.close()).catch(e=>{console.error(e);process.exit(1)})
