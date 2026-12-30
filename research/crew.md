# 舰上人员的骨架、着装与动画

采用 [OpenStax《Anatomy and Physiology 2e》第 7.1 节](https://openstax.org/books/anatomy-and-physiology-2e/pages/7-1-divisions-of-the-skeletal-system) 及 [第 8 章](https://openstax.org/books/anatomy-and-physiology-2e/pages/8-introduction) 的成人骨骼分区。身体局部坐标以米为单位，脚底为原点，面向 +Z。站姿身高约 1.72 米，头盔使总高度略有增加。角色均为虚构成年人。

| 所属分区 | 组成 | 数量 |
|---|---|---:|
| 中轴 | 颅骨 8、面骨 14、听小骨 6、舌骨 1 | 29 |
| 中轴 | 颈椎 7、胸椎 12、腰椎 5、骶骨 1、尾骨 1 | 26 |
| 中轴 | 肋骨 12 对、胸骨 1 | 25 |
| 附肢 | 双侧锁骨、肩胛骨、肱骨、桡骨、尺骨、每手腕骨 8、掌骨 5、指骨 14 | 64 |
| 附肢 | 双侧髋骨、股骨、髌骨、胫骨、腓骨、每足跗骨 7、跖骨 5、趾骨 14 | 62 |
| 合计 | 中轴 80，附肢 126 | 206 |

每名使用 Deckhand 的近景舰员和海盗驾驶员有独立的 206 个具名骨骼节点，以骶骨为根。所有节点都计入绑定矩阵。蒙皮由主要关节及手指驱动，颅骨、听小骨等内部结构随父骨一起运动。角色采用程序生成的服装和身体外形，近景脸部采用 [MakeHuman CC0 素材与表情绑定](人物.md)，不含可剥离的人体骨组织网格，骨位为实时动画近似。动作包含引导、机务作业、水兵观察和坐姿飞行。动作循环用于情景重演，未逐帧复原当日手势。

[美海军彩照 80-G-K-2638](https://www.history.navy.mil/our-collections/photography/numerical-list-of-images/nhhc-series/nh-series/80-G-K-02000/80-G-K-2638.html) 以及 [1945 年 1 月《Naval Aviation News》的航母服装图例](https://www.history.navy.mil/research/histories/naval-aviation-history/naval-aviation-news/back-issues/1940/1945/january-15.html#page=24) 用于核对美军黄色引导员与蓝色甲板人员。参考 [美海军航空母舰引导员照片](https://historylink101.com/ww2_navy/org/aircarr/AircraftCarrierPersonnel/2639.html) 的抬臂动作。日军头盔、救生衣和飞行员服饰按时代外形作概括，未核实到具体个人。着装以四类材质表达皮肤、布料、织带和金属部件。远景使用简化网格与单一材质。
