# 舰载机外形与仪表核对

机型选择以 [VF-84 在 1945 年 4 月 7 日的第 40 号空战报告，第一页](https://upload.wikimedia.org/wikipedia/commons/7/78/NDL4003755_Aircraft_Action_Report_No._40_1945-04-07_-_Report_No._2-d%2820%29-_USS_Bunker_Hill%2C_USSBS_Index_Section_7.pdf#page=1) 为准。该报告列 15 架 F4U-1D，每架一枚 500 磅炸弹与八枚 HVAR，并列有同队的 TBM、SB2C。任务结果不能由起飞挂载反推。

## 尺寸与轮廓

下表数据来自重建网格包围盒，单位为米。长度按桨毂前端至尾端量取。夜航灯外缘包括在翼展内。模型的收轮飞行高度不能直接与停机高度对比。

| 型号 | 翼展 | 长度 | 资料和重建方法 |
|---|---:|---:|---|
| F4U-1D | 12.50 | 10.20 | [史密森尼馆藏尺寸](https://www.si.edu/object/nasm_A19610124000) 与 [F4U-1 正侧俯图](https://commons.wikimedia.org/wiki/File:Vought_F4U-1_Corsair_3-view.svg)。按俯视翼弦、翼折点和侧视的发动机整流罩、背脊、尾翼定位，重构后期无顶纵梁座舱。|
| TBM-3 | 16.51 | 12.48 | [中途岛号博物馆的 TBM 规格](https://www.midway.org/visit/aircraft-gallery/tbm-avenger) 与 [美海军航空局 TBF-1 三视图](https://commons.wikimedia.org/wiki/File:Grumman_TBF-1_Avenger_BuAer_drawing.jpg)。采用近型的翼身和炮塔轮廓，后炮塔单独成形。|
| SB2C-4 | 15.16 | 11.05 | [美国海军陆战队航空器目录，第48页](https://www.marines.mil/Portals/1/Publications/Marine%20Corps%20Aircraft_1913-2000%20PCN%2019000411600.pdf#page=48) 与 [SB2C-3 正侧俯图](https://commons.wikimedia.org/wiki/File:Curtiss_SB2C-3_Helldiver_3-view_line_drawing.svg)。按 -4 型重做四叶桨、俯冲减速板的孔列和垂尾轮廓。|

三种飞机均以程序放样蒙皮和变截面翼型，翼展、长度和主要外形按照资料校准。TBM、SB2C 采用相邻改型图纸，整流罩开口、细部设备与战斗当日各架实机有出入。三视图和照片仅供比对，未直接用作游戏纹理。

## F4U 编号与外观

- [1945 年 5 月 6 日邦克山号甲板上的 F4U-1D 照片](https://commons.wikimedia.org/wiki/File:Vought_F4U-1D_Corsair_aboard_USS_Bunker_Hill_(CV-17)_on_6_May_1945_(NNAM.1996.253.7155.029).jpg) 可见尾翼及右翼背面白箭头、左翼背面星条徽、机鼻与座舱侧面的白色编号、油箱附近封缝条。使用海军蓝底色，按 [VF-84 涂装资料所列的 110 号](https://indy-amps.weebly.com/vought-f4u-corsair-kagaro-monographs-no-56-vol-ii.html) 绘制示意机。尚未核实该机号在 4 月 7 日起飞。同型 AI 共用涂装。
- [F4U 技术说明](https://naval-aviation.com/ww2/us/vought-f4u-corsair.php) 所列内翼下反 23° 和外翼上反 8.5° 用于机翼各剖面的定位，实际曲面在弯折区作平滑过渡。程序绘制 4096² 机身翼面图集，含弹仓盖、防滑带、分板、磨损和铆钉，并生成凹凸通道。
- [F4U-1D 机体尺寸图](https://www.gruppofalchi.com/files/matt-2.pdf#page=126) 用于校验主轮直径。起落架分左右支柱和尾轮，收起时向后折叠并侧转，另有分离的襟翼、副翼、升降舵和方向舵。轮舱内部、翼折机构、起落架连杆行程经过简化。主轮半径约 0.406 米，尾轮约 0.159 米。三点着舰姿态取机头上仰约 12.47°。

### F4U 主轮收放复核

[F4U 起落架与机翼构造资料](https://www.warbirdsresourcegroup.org/NARG/corsair-design.html)记载主支柱向机尾折起，收放中减震支柱自转约 90°，主轮平卧于支柱上方。两扇主轮舱门随后闭合。[Massey 航空博物馆对 FG-1D 尾轮舱门的现场观察](https://masseyaero.org/projects/corsair/corsairbits.html)也说明尾轮向后收起。前视可见的轮胎转向是侧转的一部分。

模型在翼下开出轮井并按边界绘制面板接缝。主支柱门、轮井内外两片舱门与尾轮舱门独立绕铰链运动。游戏 Unity 局部坐标以机首为 +Z。右主轮从 (1.837, -1.886, 0.715) 移到 (1.837, -0.653, -0.584)，左主轮 X 镜像。两轮接地点间距保持 3.674 米。绕 X 向后收起的 87° 为拟合重建轮井的有效转角。支柱自转采用左右相反的 90°。舱门开启角、动作时序及收起末段的轮组隐藏为游戏近似。前后视、翼下和斜视共 16 个实时画面用来核对轮胎方向、收拢路径和舱门闭合。

## 座舱读数

按 [美海军飞行手册 AN 01-45HA-1 第 I 节图 2 与图 5](https://www.vmfa251.org/pdffiles/Corsair%20Manual.pdf#page=12) 的主面板、右下副面板和仪表中心位置建模，程序绘制独立的 2048² 表盘贴图。引擎指示、气动指示、方位、姿态与时钟使用不同单位。空速指示以节为单位，外圈 0 到 200、内圈 200 到 400，长短高度指针以英尺计，升降率表以千英尺每分钟计。

仪表的时针、分针、双高度针、空速、进气压力、发动机转速、爬升率、燃油、液压、电压、缸温、罗盘、转弯针和地平线均预留独立枢轴。陀螺航向窗、三联发动机小表、开关标识和座舱管线有静态细节。读数由游戏飞行状态驱动，刻度与少数铭牌为适合实时显示而重绘。未模拟每个开关、真空系统误差和全部座舱设备。

## 攻击机驾驶舱与起落架

- TBM-3 的面板外缘、左侧飞行仪表与下方独立罗盘按 [AN 01-190EB-1 的图 33、34 影印页](https://aeroantique.com/products/autopilot-type-g-1-directional-gyro-control-tbm-avenger?variant=40654275903577) 布置，参看 [TBM-3 飞行手册](https://www.docdroid.net/file/download/QTdBsfK/grumman-tbm-3-avenger-pilots-handbook-pdf.pdf)。主起落架按 [TBF/TBM 技术描述](https://all-aero.com/2025/01/11/grumman-tbf-tbm-avenger/) 向外收起，三点停机仰角约 11.10°。
- SB2C-4 的中央陀螺仪与地平仪、下方分区、右侧手摇控制依照 [SB2C-4E 驾驶舱历史照片](https://note.com/yabugoku/n/nde6ab63afdc0) 和 [SB2C-3/-4 手册 NavAer 01-25AC-501](https://www.scribd.com/document/425152614/Curtiss-Sb2c3-4-Helldiver) 近似放样。主轮按 [SB2C 起落架说明](https://www.worldwarphotos.info/gallery/usa/aircrafts-2-3/sb2c/) 向内收起，三点停机仰角约 13.33°。模型将开裂式减速襟翼做为简化活动舵面，未分别模拟上下两片的全部联动。
- 两型机都具备主轮、尾轮、活动舵面、飞行仪表和瞄准玻璃。部分设备与 F4U 共用表盘刻度和指针算法，小表分区有调整，未建模后座的全部仪表。实机在不同批次的仪表和天线布置存在差异。
