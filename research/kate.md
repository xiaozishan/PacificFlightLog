# 九七式三号舰上攻击机 B5N2

## 史料与造型

- [Nakajima Kate 三视图](https://commons.wikimedia.org/wiki/File:Nakajima_Kate.svg)用作外形与轮位比对，机体、舵面、玻璃框与武器均由项目独立建模。参考图上的全长约 598 个绘图单位，搭配 [Pearl Harbor Aviation Museum 的尺寸、机组与挂载说明](https://www.pearlharboraviationmuseum.org/news/blog-archives/nakajima-b5n2-kate-type-97-3-carrier-attack-aircraft-at-pearl-harbor/) 和[机型资料表](https://airpages.ru/eng/jp/jp97.shtml)，使用约 10.30 米机长及 15.52 米翼展。前座、中座、后座、瞄准装置、无线电与偏右挂载按布置关系重建。
- 赤城号尾码 AI 与一道红色机身识别带采用[珠港日机标识及当年回收机资料整理](https://j-aircraft.com/faq/pearl_harbor.htm)。第一波雷击机主机和僚机以 [AI-311、AI-313](https://japanese-aviation.forumotion.com/t126-17-pearl-harbor-raid-akagi-s-torpedo-bombers)为外观参考。主机垂尾三条黄色指挥标记参见 [B5N 涂装资料讨论](https://j-aircraft.com/faq/B5N_pt2.htm)。上表面绿色、下表面灰绿、识别带宽度和具体色值属推定。机组以普通人物表现。
- 弹体外观参照历史照片中的九一式航空鱼雷与尾端附件。机内控件、舵机铰链、上反角和轮胎半径按视图推定。仪表沿用本项目机械式表盘绘制及动态指针协议，位置和刻度为游戏适配，没有按实物逐字复制。机翼保持展开，后座枪架为固定展示。

## 游戏接口及核查

使用 `src/kate.js` 和 `src/mitchell.js` 中共享的叶片、翼型、贴图与仪表生成器。运行 `node work/packKate.cjs` 输出 kate、katel 两个 StreamingAssets 包。

Unity 眼位 (0, 0.801, 0.431)。主轮中心 (±2.19, -1.697, 0.4995)，半径 0.409 米。固定尾轮中心 (0, -0.458, -6.668)，半径 0.110 米。三点同时触地时机头高 12.163323°，原点离地 1.96266 米。主轮分别围绕 Z 向内收。鱼雷节点 bomb，重心示意 (0.127, -0.984, -0.246)。

已用 RTX WebGL 检查斜前、侧面、尾追、上方与驾驶视角，核对所有顶点属性为有限值。高模 72,710 三角面、11 种材质、4 张贴图。僚机 7,292 三角面、8 种材质、2 张贴图。Unity 端由主项目另行验证。

