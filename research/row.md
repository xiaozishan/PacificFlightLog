# 福特岛战列舰列阵｜1941 年 12 月 7 日

项目的 `src/row.js` 生成以下四艘军舰，由 `node work/packRow.cjs` 打包。图纸按船体中点、设计水线换算成米制坐标。游戏内舰艏朝 +Z，水面为 Y = 0。

| 模型 | 舰名 | 舰级 | 全长 × 参考水线宽（米） | 主炮及外形识别 |
|---|---|---|---|---|
| bb48 | 西弗吉尼亚 BB-48 | 科罗拉多级 | 190.20 × 29.66 | 四座双联装 406 毫米炮，双烟囱，双笼桅，前桅有 CXAM 雷达天线 |
| bb43 | 田纳西 BB-43 | 田纳西级 | 190.20 × 29.66 | 四座三联装 356 毫米炮，双烟囱，双笼桅 |
| bb46 | 马里兰 BB-46 | 科罗拉多级 | 190.20 × 32.92 | 四座双联装 406 毫米炮，双烟囱，双笼桅，舷侧防雷鼓包 |
| bb37 | 俄克拉何马 BB-37 | 内华达级 | 177.70 × 32.89 | 首尾两座三联装及内侧两座双联装 356 毫米炮，单烟囱，双三脚桅 |

## 舰体与甲板布局

- [美国国家公园管理局珍珠港纪念地的战列舰列阵说明](https://www.nps.gov/perl/learn/historyculture/battleship-row.htm)、[NH 50770 田纳西与西弗吉尼亚并泊照片](https://www.history.navy.mil/our-collections/photography/us-navy-ships/battleships/tennessee-bb-43/NH-50770.html)和[海军档案 80-G-32596](https://www.history.navy.mil/content/history/nhhc/our-collections/photography/wars-and-events/world-war-ii/pearl-harbor-raid/post-attack-ship-salvage/general-views/80-G-32596.html)用于核对泊位与舰级特征。西弗吉尼亚和俄克拉何马在外档，田纳西和马里兰在靠岛一侧。
- [西弗吉尼亚号 1939–1941 年总布置图](https://www.researcheratlarge.com/Ships/BB48/BOGP/)的[舷侧图及中纵剖面](https://www.researcheratlarge.com/Ships/BB48/BOGP/RG19_ALPHA_West_Virginia_BB48_01.jpg)用于定位四个主炮座、舰桥、前后桅楼、烟囱、艉部吊机、弹射器、舷窗与甲板落差。主桅由相反方向交叉的斜杆围成。西弗吉尼亚的天线参照[遇袭后近照](https://commons.wikimedia.org/wiki/File:USS_West_Virginia_sunk-Pearl_Harbor-7Dec41.jpg)。
- [俄克拉何马号 1941 年改装后总布置图](https://www.researcheratlarge.com/Ships/BB37/BOGP/)中[第 2 张外形及上层建筑](https://www.researcheratlarge.com/Ships/BB37/BOGP/RG19AlphaOklahoma157370-2_a.jpg)和[第 3 张各层甲板](https://www.researcheratlarge.com/Ships/BB37/BOGP/RG19AlphaOklahoma157370-3_a.jpg)用于核对相对短的舰体、舯部单烟囱、三脚桅、炮塔组合及舰艉低甲板。
- [《美国海军舰艇资料》1935 年版](https://shipscribe.com/pubs/SDB1935.pdf#page=25)用于查主尺度、桅杆、武备、弹射器与螺旋桨数量。俄克拉何马按改装后宽度，不取入役时数据。[田纳西舰史](https://www.ibiblio.org/hyperwar/USN/ships/dafs/BB/bb43.html)给出原舰尺寸。马里兰在 1941 年改装防雷鼓包，宽度参考 [ONI 222-US 第 26 页](https://www.ibiblio.org/hyperwar/NHC/NewPDFs/USN/ONI%20Recognition%20Manuals%20and%20other%20material/ONI%20222-US.United%20States.Naval.Vessels.pdf#page=26)的 108 英尺。该识别手册为后期版本，未将其整套战时重建外观用于 1941 年。
- [Researcher at Large 炮塔分队识别色表](https://www.researcheratlarge.com/Ships/S19-7/PearlHarborBatDivMarkings.html)提供一、二、四号炮塔的识别色。西弗吉尼亚取黑、黑、红，田纳西取白、白、红，马里兰取黑、黑、蓝，俄克拉何马取红、红、蓝。三号炮塔带弹射器，顶板为灰色。

## 复原范围

同一年代的战列舰大量共用标准化舾装。马里兰与田纳西参照西弗吉尼亚的相近基本轮廓和本舰兵装资料，分别调整炮塔、舰宽、前桅设备与涂色。船底曲面与各舰横剖、当天吃水、油漆深浅、缆索与轻武器位置为推定。炮管、吊机和测距机可超出型宽。制作了航空弹射器与回收吊机，未在甲板上固定逐架水上飞机。游戏内泊位距离顾及炮管净空。

船壳、水线、木甲板和机械表面使用程序绘制纹理，另有独立金属与观察窗材质。每舰五个网格、三套贴图，烘入十二方向近场遮蔽。打包后已逐一校验 4 艘舰的顶点数值、索引边界与二进制长度。
