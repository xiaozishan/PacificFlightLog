# 埃塞克斯级舰队航母｜1945 年 4 月 7 日

## 参战编成

[美国海军历史与遗产司令部 H-044-3](https://www.history.navy.mil/about-us/leadership/director/directors-corner/h-grams/h-gram-044/h-044-3.html)与[大和号行动记录](https://www.combinedfleet.com/yamato.htm)用于判定当天派出攻击机的快速航母。参照[冲绳战役背景资料 H-044-1](https://www.navintpro.org/assets/components/pdf/H044.1Okinawa.pdf#page=4)区分 3 月与 4 月的编成变化。汉考克号在黄蜂号受损后从第 58.3 特混大队调到第 58.1 特混大队。下表只列本模块对应的七艘舰队航母。

| 舰名 | 舷号 | 特混大队 | 舰艏 | 模型涂装依据 |
|---|---|---|---|---|
| 埃塞克斯 Essex | CV-9 | 58.3 | 短 | Measure 21 单色深海军蓝 |
| 约克城 Yorktown | CV-10 | 58.4 | 短 | 33/10A 斑块迷彩，按前期照片推定 |
| 无畏 Intrepid | CV-11 | 58.4 | 短 | Measure 22，深蓝水线带与灰色上部 |
| 大黄蜂 Hornet | CV-12 | 58.1 | 短 | 33/3A 斑块迷彩 |
| 邦克山 Bunker Hill | CV-17 | 58.3 | 短 | Measure 21 单色深海军蓝 |
| 汉考克 Hancock | CV-19 | 58.1 | 长 | 32/3A 斑块迷彩，按前期照片推定 |
| 本宁顿 Bennington | CV-20 | 58.1 | 短 | 32/17A 系列，具体版次推定 |

## 造型和比例

以 [NavSource 邦克山号历史图集](https://www.navsource.net/archives/02/17.htm)中的[俯视图和右舷图](https://www.navsource.net/archives/02/021741.jpg)定位前后升降机、左舷外置升降机、右舷舰岛、前后两对双联装 127 毫米炮、甲板走道、舷侧炮台和船体的主要比例。美国海军造舰局 [S-511-45 总布置方案](https://www.ibiblio.org/hyperwar/OnlineLibrary/photos/images/s-file/s511-45c.htm)和[美国海军识别手册 ONI 222-US](https://www.ibiblio.org/hyperwar/NHC/NewPDFs/USN/ONI%20Recognition%20Manuals%20and%20other%20material/ONI%20222-US.United%20States.Naval.Vessels.pdf#page=42)用于核对舰级外形。早期设计和战时改装细部有差别。

短艏舰采用 872 英尺，即约 265.8 米，长艏舰采用 888 英尺，即约 270.7 米。两者的水线长约 249.9 米、型宽约 28.35 米。长艏型调整前伸角及飞行甲板与舰首的相对位置，为两座四联装 40 毫米炮留出射界。相关尺寸见[大黄蜂号说明](https://en.wikipedia.org/wiki/USS_Hornet_%28CV-12%29)和[列克星敦号历史建筑记录](https://npgallery.nps.gov/GetAsset/3dc85da0-3e51-4811-aada-33c4c3f767c0#page=4)。飞行甲板统一放在模型静水面上方 17.2 米，便于飞机与甲板接触计算，未按各舰当天载荷逐舰修正。

## 涂装与建模边界

[美国舰艇战时迷彩图案索引](https://usndazzle.com/ships.php?category=1&class=1)收录各舰的设计图号。[1945 年 3 月乌利西照片辨认资料](https://www.navsource.net/archives/02/021318.pdf#page=1)将埃塞克斯和邦克山列为已换装 21 号方案的短艏舰。[无畏号舰史及涂装笔记，第 26 页](https://shipbucket.com/references/epdf.pub_warships-data-4-uss-intrepid.pdf#page=28)记载该舰在 1944 年 12 月维修时换成 22 号方案，并介绍了黑色甲板舷号和白色标线。[大黄蜂号涂装沿革](https://www.its.caltech.edu/~drmiles/camouflage.html)将下一次改涂时间列为 1945 年 7 月。

七艘舰使用同一舰级参数模型，区分首型、舰艏炮位、雷达、部分炮台、弹射轨、舷号和涂装。舰岛、甲板痕迹和迷彩边界由程序重建，仍有部分姊妹舰共用构件。公开资料不足以确认每艘舰在 4 月 7 日的全部改装细节、迷彩分界和每个临时炮位，也未取得每艘舰同日独立的完整三视图。机库以遮蔽舱壁、开口和滑门表现，内部舱室省略。

## 资源与验证

`src/carriers.js` 提供 `carrier(id)`，依次支持 `essex`、`yorktown`、`intrepid`、`hornet`、`bunkerhill`、`hancock`、`bennington`。每舰使用五个静态索引网格，共 64,878 至 67,050 个三角面。舰体、横铺飞行甲板和机械表面使用独立程序纹理。顶点色包含 12 个方向的近场遮蔽。七个型号均已校验位置、法线、UV 与顶点色不含无穷或非数值。
