using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1Full;
using AnoMech.Scenarios.Umad.P1GravenImage1;
using AnoMech.Scenarios.Umad.P1GravenImage2;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P2Full;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P3LimitCut;
using AnoMech.Scenarios.Umad.P4Full;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Flood;
using AnoMech.Scenarios.Umad.P5Full;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad;

// Bird PF practice handbook and lessons for Dancing Mad Ultimate.
internal static class UmadTeaching
{
    private const uint ColorGold = 0xFF55DAFFu;
    private const uint ColorCyan = 0xFFFFD866u;
    private const uint ColorGreen = 0xFF74EA96u;
    private const uint ColorCoral = 0xFF5566FFu;
    private const uint ColorViolet = 0xFFFF96D2u;

    private static readonly string[] SeatNames = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];
    private static readonly string[] SpotNames8 = ["南(C)", "东南(3)", "东(B)", "东北(2)", "北(A)", "西北(1)", "西(D)", "西南(4)"];

    private static string Seat(PartyRole role) => SeatNames[(int)role];
    private static bool IsDps(PartyRole role) => role.IsDps();
    private static bool IsHealer(PartyRole role) => role is PartyRole.RegenHealer or PartyRole.ShieldHealer;
    private static bool IsTank(PartyRole role) => role.IsTank();

    internal static TeachingOverview OverviewForStage(int stage) => stage switch
    {
        1 => new TeachingOverview(
            "绝妖星 P1 · 凯夫卡与众神之像",
            "国服野队 · 鸟野一套（1神像TH左 / 2神像MT组北 / 3神像方逆全固定）",
            [
                "先看环色认元素，再看【蓝球=真】按提示处理；【红球带问号=假】反向处理（假分摊当分散，假冰/雷踩进橘黄提示里）。",
                "进真P3必做解谜：全场必须成功完成 3次【连环环陷阱】4人传毒 + 2神像踩完4滩黑泥 + 3神像混乱踩完16个箭头。",
                "三大固定分组：1神像 TH左/DPS右；2神像 MT组(MT/H1/D1/D3)北、ST组(ST/H2/D2/D4)南；3神像 A=MT/D3, B=ST/D4, C=D2/H2, D=D1/H1。",
                "血量压至 15% 以下转场进 P2（神凯夫卡）。"
            ],
            P1Chapters),
        2 => new TeachingOverview(
            "绝妖星 P2 · 神凯夫卡（遗弃末世）",
            "国服野队 · 鸟野一套（2222 混优闲固 1238 / 异三角 T逆人群顺）",
            [
                "【咏唱危机】8轮双人塔：固定搭档 MT+H1 / ST+H2 / D1+D3 / D2+D4。同组带【分摊】的是 A组（踩1/2/3/8轮），双扇/双钢是 B组（踩4/5/6/7轮）。",
                "偶数轮插播分身半场刀，口诀：【过去塔之间，未来塔对面】；第8轮后全员去 A点集合（过去留A不动、未来对穿C）。",
                "结尾【异三角+破坏之翼】：先看单翼亮哪边躲对面；第1轮三角炸完穿入——双T从A逆时针(含A) ST最远MT最近，人群从A顺时针(不含A)站靠内第一环。",
                "将神凯夫卡压至 1 HP 且 P1 解谜全部完成即进入真 P3。"
            ],
            P2Chapters),
        3 => new TeachingOverview(
            "绝妖星 P3 · 艾克斯迪斯 & 卡奥斯（双神）",
            "国服野队 · 鸟野一套（一运夜音 / 二运一人一根线 HDT / 踩塔 NoCCHH）",
            [
                "【决战】按分组站位，结算后看自己的防火墙：α 打卡奥斯，β 打艾克斯迪斯。双神会定期平血，先击杀一只解除防火墙，再于狂暴读完前集火剩下的一只。",
                "一运【夜音式】：拉艾克斯迪斯的T先去蓝水晶，人群认红火水晶——2个火点名站火水晶±45°分散，其余6人火水晶抱团分摊；随后【真空波】按顺逆风调整面向，T开LB3，击退后八人抱团分摊龙卷风。",
                "【麻将冲锋】从起点对面反向数，1号偏22.5°，之后每号隔45°，贴场边。",
                "二运【黑洞】鸟野 HDT（H2>H1>D3>D2>D1>D4>MT>ST）：按自动头标 攻123/锁123/禁12 顺时针找线，按安全位避障；收尾【NoCCHH】中放1黄圈、以末轮凯夫卡为12点，TN 12点/DPS 6点放2黄圈，分摊与左右塔互换。"
            ],
            P3Chapters),
        4 => new TeachingOverview(
            "绝妖星 P4 · 凯夫卡说（三神合奏）",
            "国服野队 · 鸟野一套（鸳鸯锅看无之泛滥 / 水雷ABCD / 人前人后石化眼）",
            [
                "核心机制【问号反转】：三神读条若带【红问号=假】则效果反转；凯夫卡存魔+放出规律：同真或同假=最终真，一真一假=最终假。",
                "【无之泛滥(鸳鸯锅)】极简口诀：只看无之泛滥读条有无问号！真→超越死亡吃同色、亚拉戈吃异色；假→反过来！严禁跨中线即死直线！",
                "两轮水雷固定站位：【TN 3人分摊12点(A)/单人3点(B)，DPS 3人分摊6点(C)/单人9点(D)】；【加速度炸弹】真停手别动、假保持移动。",
                "两轮石化眼【人前人后】：真眼在后面向BOSS，人群在前背对双眼、假眼两眼在前互看、人群在后面向双眼；压至 25% 以下进 P5。"
            ],
            P4Chapters),
        _ => new TeachingOverview(
            "绝妖星 P5 · 魔法少女凯夫卡（最终阶段）",
            "国服野队 · 鸟野一套（魔击 A/4/3 · 洪水2穿1 · 交响曲正八方 · 三星顺找异/逆找双）",
            [
                "【魔击】职能分摊：双T=A点(北)，双奶=4点(西南)，4DPS=3点(东南)，带1s魔易伤绝对不可重叠。",
                "【洪水】旋转直线地火：8人抱团先躲1、2轮公共安全区，第1、2波各炸完穿一次，站定吃完分摊。",
                "【癫狂交响曲】正八方：1波吃过神圣的人2波退外圈(12m)，没吃的人进内圈(8m)引导；2波分摊后神圣T先挑衅、核爆T再去A场边，神圣T在A开无敌、其余6人去C点！",
                "【三星踩塔】：有易伤从同色塔顺时针找第1座异色塔；闲人从A点逆时针找亮2座的塔！龙卷站内半圈、地震站外半圈；最后【遗弃末世】4点起跑顺时针90°分摊4轮。"
            ],
            P5Chapters),
    };

    // ===================== ZERO-GUIDE HANDBOOK CHAPTERS (P1 - P5) =====================

    private static readonly IReadOnlyList<TeachingGuideChapter> P1Chapters =
    [
        new(
            "真假球总则与解谜条件",
            "凯夫卡的【玄乎乎魔法】会同时放出两种属性（火+冰 / 雷+冰 / 火+雷），并随机在属性球上撒谎：\n" +
            "• 蓝球 = 真话：老老实实按提示处理（躲开地面橘黄范围、按头顶图标分摊或分散）。\n" +
            "• 红球带问号 = 假话：必须彻底反着来！假火→分摊与分散互换；假冰/假雷→地面橘黄AOE提示反而是安全区，必须踩进去！\n" +
            "• 进真P3的隐藏解谜（漏任何一项都会在P2打完后假过本！）：①全场3次【连环环陷阱】4人传毒全成；②2神像踩爆全部4滩黑泥；③3神像混乱踩爆全部16个传送箭头。",
            "先看环的颜色认元素，再分别看蓝球或红问号。上下位置不作为判断依据。\n" +
            "• 一神像先读冰火，再读冰雷。\n" +
            "• 三神像读火雷，另看北侧神像的眼睛。\n" +
            "每种元素单独判真假。",
            "火看分摊或分散，冰看扇形，雷看直线。\n" +
            "例如火环带红问号、冰环是蓝球，头顶显示分摊，就要分散并避开冰扇形。"),
        new(
            "死刑节奏（毁荡 & 超驱动）",
            "• 【恶狠狠毁荡】：对一仇、二仇连续劈出两次 120° 大扇形魔法死刑（第二次无预警读条！）。非T站在BOSS正面会被瞬间劈死。\n" +
            "• 【超驱动】：1神像和2神像结束的【制裁之光】AOE后，BOSS对一仇无读条瞬发三连范围魔法死刑，会波及周围队友。",
            "看到读条【恶狠狠毁荡】时，非T立刻确认自己在BOSS南侧背后；看到【制裁之光】全屏AOE打完，立刻远离当前主T（一般拉在北侧）。",
            "鸟野双T固定把BOSS拉在北侧背对人群：主吃T减伤或无敌连吃两刀，另一T在第一刀后挑衅，让原一仇变二仇；非T全程站BOSS正南身后安心输出治疗。"),
        new(
            "1神像 · 连线击退与冰火",
            "北侧神像是击退源，A 只是方向标。通常连 TN 或 DPS 一组四人，点名前减员可能跨组补线。看自己有没有线。",
            "① 先看自己身上有没有连向场北高神像的线（有线=要吃向南击退，无线=不飞）；\n" +
            "② 同时抬头看凯夫卡头顶【冰火】的蓝球/红问号，以及地面两个对角冰扇形提示（左上右下 或 右上左下）。",
            "鸟野【TH左(西)、DPS右(东)】固定半场！\n" +
            "• 冰安全象限一斜对角必定一西一东，TH去西侧安全象限、DPS去东侧安全象限。\n" +
            "• 有线先往北靠，离中轴越远，落点越偏外。目标在北半场时靠北沿起步，落地后补到分散位。目标在南半场时从中线附近借击退过中。无线直接到位。\n" +
            "• 分摊靠近 BOSS。分散时面向BOSS，MT组左、ST组右，T 和近战内，奶和远程外。\n• TN 左上时 A 侧 MT/H1、D 侧 ST/H2，左下时 D 侧 MT/H1、C 侧 ST/H2。\n• DPS 右上时 B 侧 D1/D3、A 侧 D2/D4，右下时 C 侧 D1/D3、B 侧 D2/D4。"),
        new(
            "1神像 · 激光排队/补塔/1传毒",
            "• 【波动炮激光 + 爆炸塔】：下神像点名随机2TH+2DPS发射直线激光，被照到的人获得易伤并在脚下生成1座火塔。激光叠射或带易伤抢踩塔都会死，漏塔则全屏炸团。\n" +
            "• 【连环环陷阱（1传毒）】：点名1TH+1DPS挂5秒红毒，倒计时结束触发4人人数检测小分摊+击退——毒持有人不动不掉血，3名队友站他内侧一起分摊并被弹飞到对面半场！少人或漏传直接断解谜！",
            "• 激光前看队友横向一字排队；激光落完立刻看自己脚下有没有出塔（出了塔=你有易伤不能踩；没出塔=你是补塔人！）。\n" +
            "• 补塔同时看自己状态栏有没有5秒红毒【连环环陷阱】；传毒飞过去落地立刻抬头看【冰雷】真假球！",
            "• 激光排队口诀：东西半场沿BOSS左右一字排开——西侧外→内【H2-H1-ST-MT】，东侧内→外【D1-D2-D3-D4】，互不穿糖葫芦。\n" +
            "• 排队等激光锁定脚下塔位。被击中后立刻离开原位，练习时统一向南退。未中者按同侧从左到右顺序补塔，别提前横穿队友。\n" +
            "• 1传毒：TH留西半场、DPS留东半场，【毒站外侧(±7m)，无毒3队友贴毒内侧(±5.2m)】，击退一弹正好把无毒3人送到对面半场！落地立刻找本半场最近的冰+雷交集安全格。"),
        new(
            "2神像 · 重力弹/岩石弹与1外2内",
            "2神像连续考两轮组合点名：\n" +
            "• 高左神像连线4人【重力弹】：2人分摊紫圈（可2个紫圈叠一起4人分摊），判定后在脚下永久留下一滩【未激活黑泥】——在2传毒前任何人碰到黑泥直接团灭！\n" +
            "• 低右神像连线4人【岩石弹】：6m单人爆炸，绝不能炸到任何队友，也绝不能炸到南北场边的黑泥，否则立即团灭！",
            "① 先看开场【扩大大冰封】蓝球/红问号，在南北场边微调一步避开真冰；\n" +
            "② 看自己身上的线连向【高左神像(重力弹留黑泥)】还是【低右神像(岩石弹等下去四角单炸)】；\n" +
            "③ 每轮重新看连线，随机练习可能连续同种点名。指定练习按所选组合处理。",
            "鸟野【MT组北、ST组南，1外2内】：\n" +
            "• 预分组：MT组(MT/H1/D1/D3)固定去北(A侧)，ST组(ST/H2/D2/D4)固定去南(C侧)。\n" +
            "• 1外2内：第1轮4人贴【南北最外场边】分摊放黑泥，第2轮4人缩到【南北内圈】放黑泥，排成整齐的一条线互不阻挡。\n" +
            "• 每次黑泥一落地立刻离开！岩石弹4人立刻去四角单人分散，重力组缩回BOSS南北脚下防被岩石弹炸到。"),
        new(
            "2神像 · 半场刀 & 2传毒4人踩泥",
            "• 【神像半场刀】：每轮岩石弹炸完后，场北神像会亮起一颗大光球，劈掉整整半个场地。\n" +
            "• 【2传毒 + 踩黑泥】：第2次传毒结束后，场上全部4滩黑泥会变暗发光激活！每滩黑泥必须4人一起踩进去分摊引爆（单人提前踩会直接被炸死！），4滩全清才算2神像解谜成功。",
            "• 光球看色口诀：【左紫球打西半场 → 去东躲；右黄球打东半场 → 去西躲】！\n" +
            "• 第2次半场刀刚结束，看自己状态栏谁手里握着第2轮红毒【连环环陷阱】。",
            "• 2传毒改南北分组：【TH全部去北(A侧)、DPS全部去南(C侧)】——同样是【毒站外侧，无毒3队友站内侧】！\n" +
            "• 巧妙之处：击退把TH的3个无毒队友弹去南边，正好和留在南边的DPS原毒凑成4人；把DPS的3个无毒队友弹去北边，正好和北边的TH原毒凑成4人！\n" +
            "• 踩泥口诀：【先内后外】——原毒稍微等1秒等对面3人落齐，4人一起先进内圈黑泥，炸完再一起进外圈黑泥！"),
        new(
            "3神像 · 方逆排16个传送箭头",
            "【唰拉拉传送】给全员每人挂 2 个方向箭头（7秒先落、10秒后落），落地后变成地面传送阵：踩上去会把人沿箭头方向强行推6m！场上共16个箭头：\n" +
            "• 两枚箭头间距不足4m会直接相撞抵消 → 解谜失败！\n" +
            "• 任何人在【非混乱状态】误踩箭头 → 解谜失败！\n" +
            "• 混乱结束后哪怕漏踩1个箭头 → 解谜失败！",
            "看自己状态栏的2个方向箭头（↑上/↓下/←左/→右）以及它们的倒计时（7秒先落、10秒后落）：\n" +
            "• 两个箭头方向相同 = 【同向组】（4人）\n" +
            "• 两个箭头方向不同 = 【异向组】（4人，一定是相邻的两个方向，用来拼正方形的四个角！）",
            "鸟野【大正方形·逆时针（方逆）】：\n" +
            "想象场地上有一个边长24m（距场中12m）的正方形，4条边首尾相连逆时针接力：\n" +
            "• 北边(Z=-12) 全指 ←左，西边(X=-12) 全指 ↓下，南边(Z=+12) 全指 →右，东边(X=+12) 全指 ↑上！\n" +
            "• 同向先放正点，再沿箭头反方向走约 6 米放第二枚。双左先 A 再往东，双下先 D 再往北，双右先 C 再往西，双上先 B 再往南。\n" +
            "• 异向组：把自己的2个箭头卡在对应的角和相邻边上，刚好把四条边无缝连成一个16连环大闭环！\n" +
            "• 放完第2个箭头立刻沿安全缝隙跑出箭头区，切忌踩到刚落下的箭头！"),
        new(
            "3神像 · 3传毒/全固定混乱/神像眼",
            "• 【3传毒】：最后一次4人传毒，传完毒彻底消失。\n" +
            "• 【混乱/睡眠连线】：高处女神连4人挂【混乱(6秒自动直线走向最近队友)】，低处凯夫卡连4人挂【睡眠(站定不动)】。混乱者必须一脚踩进正点箭头，连续被传送4次，4×4=16个箭头全部清空！\n" +
            "• 【神像威光(视线) + 最终火雷】：混乱一结束立刻同时考眼睛面向 + 真假火雷！",
            "① 3传毒完立刻去自己职业的【全固定正点夹心位】，路上绕开16个箭头！\n" +
            "② 踩箭头的同时抬眼瞄场北神像眼睛：【东北亮紫眼 = 普通视线(背对东北)；西北亮黄问号眼 = 反转视线(必须面对西北)】！\n" +
            "③ 混乱刚解，立刻看凯夫卡头顶【火雷】蓝球/红问号。",
            "• 3传毒：TH去西北1点、DPS去东南3点，毒站外、队友站内。\n" +
            "• 全固定夹心（记住自己1个固定点即可，不用管谁混乱谁睡眠！）：\n" +
            "  A(北)=MT内/D3外，B(东)=ST内/D4外，C(南)=D2内/H2外，D(西)=D1内/H1外。\n" +
            "  原理：每一对必是1名TH+1名DPS，永远一人混乱一人睡眠，正好把正点(±12m)箭头夹在中间，混乱者沿线踩箭。两人要对准箭头中心，落点偏离下一枚就可能断传！\n" +
            "• 最终火雷与夹心分开记。分摊 TN 去 1、DPS 去 3。分散 MT 认 1、ST 认 4、D1 认 2、D2 认 3，H1 认 A、H2 认 D、D3 认 C、D4 认 B。先按雷真假调整，再紫背黄看。"),
    ];

    private static readonly IReadOnlyList<TeachingGuideChapter> P2Chapters =
    [
        new(
            "终末双腕 & 咏唱危机底层原理",
            "• 【终末双腕】：每次读条对当前一仇发动一次物理死刑，按安排双T分摊或指定T开无敌单吃，非T切勿进BOSS正面。\n" +
            "• 【遗弃末世（8轮双人塔）】：开场每人身上获得 4层【咏唱危机】，必须成功踩 4次 双人塔才能清完；8轮结束后的【制裁之光】会检测全员，只要有1人还剩层数就会团灭！\n" +
            "• 每轮场边会刷新 2座双人塔，每座塔必须【恰好2人】踩（人少会炸塔，多人误踩会打乱后续分配）。",
            "看两处：①状态栏【咏唱危机】剩余层数（开场4层，每踩1轮减1层）；②观察自己的头顶标记（踩塔者减层后换标，闲人保留原标记）：\n" +
            "• 【分摊(驱动)】：至少3人分摊小圆\n" +
            "• 【扇形(波动)】：朝离自己最近的1名队友劈出90°扇形\n" +
            "• 【钢铁(散碎)】：自身小圆爆炸，远离人群！",
            "开荒先把核心铁律刻进脑子：每轮共8人，4人进双塔（每塔2人）、4人在塔外做闲人（帮忙分摊、引导扇形、避开钢铁）！8轮下来每人正好踩4轮、当4轮闲人，完美清空4层！"),
        new(
            "2222 混优闲固（A组1238 / B组4567）",
            "踩塔者结算原标记并减1层，剩余层数大于0才领新标记，闲人保留原标记。正常分组下，开场及第2、4、6轮后全队合计3扇、3钢、2摊。第7轮后B组清空，第8轮后A组清空。",
            "开局第1轮头顶一亮，立刻只看【自己和固定搭档】的图标：\n" +
            "• 固定4对搭档：MT+H1、ST+H2、D1+D3、D2+D4。\n" +
            "• 只要你和搭档里【有人带分摊】→ 你们就是 A组！\n" +
            "• 若你和搭档是【双扇形 或 双钢铁】→ 你们就是 B组！",
            "口诀：【A组踩 1、2、3、8 轮，B组踩 4、5、6、7 轮】！\n" +
            "全程以【BOSS为12点、亮起的双塔为6点】：\n" +
            "• 奇数轮(1/3/5/7)：左塔固定【分摊+扇形】、右塔固定【钢铁+分摊】；闲人T/H站左塔外帮分摊并引走扇形，闲人近/远站右塔外帮分摊并避开钢铁！\n" +
            "• 偶数轮左塔双扇形、右塔双钢铁。闲人 TN 左、DPS 右。\n• 第 1 轮两个分摊中，与扇形同属 TN 或同属 DPS 的去左塔，另一个去右塔。\n• 偶数轮同图标进塔后左右错开。面向 BOSS，记住踩塔结算瞬间自己在哪座塔、在同伴哪一侧。\n• 第 2→3、4→5、6→7 轮换分摊：来自不同塔，原左去新左、原右去新右；来自同塔，左扇或左钢去新左，右扇或右钢去新右。引导分身后不重新排位。"),
        new(
            "过去/未来终结 & 消灭之脚",
            "每逢【偶数轮(第2、4、6、8轮)】踩塔时，BOSS与3个分身会读条【过去终结】或【未来终结】，紧接着冲向人群位置劈出 180° 半场刀【消灭之脚】！\n" +
            "• 【过去终结】：打分身【背面】180°半场。\n" +
            "• 【未来终结】：打分身【正面】180°半场。",
            "偶数轮踩塔时务必瞄一眼BOSS读条名，记住是【过去终结】还是【未来终结】！（实战怕忘可打开战斗消息窗回看敌人技能名）。",
            "黄金八字口诀：【过去塔之间，未来塔对面】！\n" +
            "• 第2/4/6轮踩完后：若是过去终结→全员去【下一轮新双塔之间】集合；若是未来终结→全员去【下一轮新双塔对面】集合，统一把半场刀引导向场外！\n" +
            "• 第8轮结束后：全员统一去【A点】集合引导最后一次——若第8轮是过去终结就【留在A点不动】，若是未来终结就引导完立刻开疾跑【对穿去C点】！"),
        new(
            "破坏之翼·单翼 & 3-1-3 异三角",
            "【制裁之光】之后进入P2压轴连招：\n" +
            "• 先出【破坏之翼·单翼】：BOSS左翼或右翼发光，劈掉对应的整半个场地。\n" +
            "• 同时场边分3轮落下金色三角地火【异三角】，落点数量固定为【第1轮3个 → 第2轮1个 → 第3轮3个】！等首轮钢铁炸完再进首轮空位，边缘仍要避开后续的钢铁。",
            "① 看BOSS哪边翅膀发光（东翼亮打东→去西躲；西翼亮打西→去东躲）；\n" +
            "② 躲单翼的同时用余光盯牢场边【最先亮起的3个第1轮三角】位置！",
            "先去不发光侧躲单翼半场刀，躲完立刻回场中开疾跑，眼睛盯紧第1轮的3个三角位置，等第1轮爆炸特效一闪瞬间穿进去！"),
        new(
            "破坏之翼·双翼（远近死刑）与压血",
            "双翼锁定离凯夫卡最近和最远的两人，各自承受一次圆形死刑。第三轮钢铁和双翼连着判定，等双翼锁定后再集合。",
            "以 A 为 12 点，记住首轮三个三角。躲完单翼回场中，等第一轮钢铁炸完再进空位。注意场中三角的尖端和两侧还没炸的顶点。",
            "双T从A逆时针(含A)，人群从A顺时针(不含A)，各取首个第一轮三角。\n" +
            "• MT 在双 T 区靠内引导最近，避开场中三角的钢铁。相邻位置若是第二轮，等它炸完再靠过去。\n" +
            "• ST 在同一区域贴边引导最远，和 MT 拉开，各自开减伤。\n" +
            "• 六人去人群区，由场边往内一环集合。比 MT 远、比 ST 近，不跟 ST 贴边。\n" +
            "• 随后处理最后一次【终末双腕】，把神凯夫卡压至 1 HP 且P1解谜全成即进入真 P3！"),
    ];

    private static readonly IReadOnlyList<TeachingGuideChapter> P3Chapters =
    [
        new(
            "双神防火墙与平血规则",
            "练习中全员存活时，按职能分别比较到卡奥斯的距离。最近的 1T、1H、2D 拿 α，其余拿 β。两名治疗即使站在同侧，也会分到不同组。",
            "开场和麻将后的两次【决战】都要看自己的状态：α 打卡奥斯，β 打艾克斯迪斯。第1次防火墙在艾克斯迪斯开始读条钢铁【暴雷】时解除，第2次持续到任一 BOSS 倒下。",
            "练习默认卡奥斯组第一次 ST、H2、D1、D2，第二次 MT、H2、D1、D2，其余去艾克斯迪斯。按队内约定提前站位，结算后以实际状态为准。"),
        new(
            "一运 · 夜音式（火水晶 + 聚爆 + 暴雷）",
            "【深层痛楚】在场周刷出火/水/风三颗水晶并赋予全员水/火/风DEBUFF：\n" +
            "• 火点名【混沌之炎】：5m圆AOE+魔易伤，不能贴队友。\n" +
            "• 水点名【混沌之水】：10m月环AOE。\n" +
            "• 期间穿插艾克斯迪斯【暴雷】(对最近2连8m死刑)与卡奥斯【经度/纬度聚爆】(连续两刀90°十字扇形)。",
            "① 一眼找出红色【火水晶】在哪里，拉艾克斯迪斯的T先去对面的蓝水晶放钢铁，读条锁定后返回！\n" +
            "② 看状态栏自己有没有【混沌之炎(火点名)】；\n" +
            "③ 看卡奥斯读条：【经度聚爆 = 先打前后、后打左右；纬度聚爆 = 先打左右、后打前后】。",
            "鸟野【夜音式】极简打法：卡奥斯拉向红水晶，艾克斯迪斯先拉到蓝水晶，双连暴雷后再拉回红水晶。\n" +
            "• 2个火点名去火水晶两侧 ±45° 单人分散（TN逆时针45°、DPS顺时针45°），其余6人（含水点名）紧贴火水晶6人抱团硬吃！\n" +
            "• 暴雷时由单吃T贴近艾克斯迪斯开无敌吃两下，其余7人留在火水晶附近远离10m以上。\n" +
            "• 聚爆先站安全侧躲第1刀，一炸立刻90°切进刚炸过的位置躲第2刀！"),
        new(
            "一运 · 真空波顺逆风 & 麻将冲锋",
            "• 【本影爆碎】：卡奥斯锁定全场最远玩家超级跳距离衰减AOE。\n" +
            "• 【真空波 + 顺/逆风】：艾克斯迪斯全屏击退！每人开局带【混沌之风】或【混沌之逆风】，必须按指定朝向吃击退才能消风——正背判定各为左右45°，侧身不能消风，朝反会被击飞！\n" +
            "• 【麻将冲锋】：凯夫卡分身从某标点顺/逆时针依次刷出并给全员标1~8号，随后从起点按【反方向】依次对1~8号直线距离衰减冲锋（不贴死场边即死！）。",
            "① 提前记住凯夫卡分身从哪个标点起手、按顺时针还是逆时针刷出；\n" +
            "② 看自己风图标里的小人：【小人背面向上 = 混沌之风(背对艾克斯迪斯)；小人正面向上 = 混沌之逆风(面对艾克斯迪斯)】！\n" +
            "③ 看自己头顶 1~8 号麻将数字。",
            "• D3引导本影爆碎后回团。T先对准面向再开LB3覆盖龙卷风。击退后八人抱团分摊，风伤结算再去麻将位。\n" +
            "• 从分身起点对面反向数，1号偏22.5°，之后每号隔45°。例如从A顺时针出，1号站C与3之间，2号站3与B之间，依次贴边。"),
        new(
            "二运 · 地震1血与鸟野HDT标点",
            "【地震】把全员打成 1 血，并附加两类关键DEBUFF：\n" +
            "• 【混沌之土】（全员8人，分3档倒计时）：倒计时结束若未解除直接暴毙！唯一解法是【吃满3次黑洞射线触发致命伤，激活混沌之土锁1血解除】！\n" +
            "• 【混沌之泥土】（随机2人）：血量回满100%瞬间立刻解除并引爆一次全屏地震（带2秒土易伤，连续两炸必团灭！）。",
            "① 奶妈看团队列表哪2人带【混沌之泥土】，绝不能同时奶满！优先抬满带泥土的治疗，隔约3秒等土易伤消了再抬满另一人。\n" +
            "② 全员看自己头顶自动标上的鸟野HDT头标：【攻1/攻2/攻3 → 锁1/锁2/锁3 → 禁1/禁2】。",
            "鸟野固定优先级 HDT：【H2 > H1 > D3 > D2 > D1 > D4 > MT > ST】。\n" +
            "按倒计时长短分3批解土：\n" +
            "• 短土(攻1/攻2/攻3)先解，中土(锁1/锁2/锁3)接力，长土(禁1/禁2)收尾！每人记清自己头标对应的接力波次即可。"),
        new(
            "二运 · 黑洞一人一根线 / 耳光 / 白洞",
            "• 【黑洞接线】：场边刷新3个会连线射直线的黑洞（场内还有碰到就炸黑火花的静止干扰黑洞）。吃1次线得1层【无之侵蚀】、2层变腐蚀、第3次触发致死伤正好解掉【混沌之土】！但如果把线往场中拉，直线会横扫全团！\n" +
            "• 【响亮亮耳光】：巨型凯夫卡举手劈半场，同时判定8人分摊或THD三向分散。\n" +
            "• 【白洞】：判定时未满100%血会石化，低于50%血直接秒杀！",
            "① 以巨型凯夫卡为12点，顺时针给场边3个射线黑洞编号：①号、②号、③号；\n" +
            "② 耳光看巨型凯夫卡举哪只手：【举右手打左侧 → 去右半场8人抱团分摊；举左手打右侧 → 去左半场按T/H/D三向分散】；\n" +
            "③ 读条【本色出演的我】时凯夫卡会趴桌打场中大直线，第4波禁2单带线分边躲避！",
            "鸟野 HDT 按头标接线。每轮以巨大凯夫卡为 12 点顺时针数线。箭头表示下一次判定。\n① 攻1 → 攻1、攻2\n② 攻1、攻2、攻3 → 锁1、攻2、攻3 → 锁1、锁2、攻3\n③ 锁1、锁2、锁3 → 禁1、锁2、锁3 → 禁1、禁2、锁3\n④ 禁1、禁2 → 禁2 单独收尾，其余人去另一半场。\n" +
            "接线时让射线沿场边向外，避开静止黑洞和人群。\n" +
            "• 身上【混沌之土】锁1血解除后立刻回场中交给下一位接力队友！不拉线时待在场中避开静止干扰黑洞，千万别抢队友的线。"),
        new(
            "收尾 · NoCCHH踩塔与强化冰封",
            "黑洞4波结束后进入P3收尾三连：\n" +
            "• 【冰封】：连续在脚下放两轮黄圈。\n" +
            "• 【轰隆隆跺脚 + 轰击】：凯夫卡双脚处刷新西/东两座双人塔，同时卡奥斯连续点名两次4人职能分摊（先点TN组或DPS组，第2轮互换）。\n" +
            "• 【大爆炸 + 强化冰封】：场中大圆爆炸，紧接着强化冰封结算——结算瞬间如果角色静止不动会被直接冻结+伤害降低！",
            "以第4波黑洞凯夫卡的位置为12点方向：\n" +
            "① 看卡奥斯第1轮分摊点的是【TN组】还是【DPS组】；\n" +
            "② 踩完两轮塔后盯紧【强化冰封】读条，读条结束前后务必保持移动！",
            "鸟野【NoCCHH】口诀：\n" +
            "• 以末轮巨大凯夫卡为 12 点。第一圈放中，第二圈 TN 往 12 点、DPS 往 6 点，左右塔也跟着转。\n" +
            "• 分摊与踩塔：被点分摊的4人立刻回【场中4人分摊】，没点分摊的4人去踩双人塔（固定【MT/H1/D1/D3左塔、ST/H2/D2/D4右塔】，左塔先炸先换人、右塔后炸后换人）！\n" +
            "• 躲开场中爆炸并保持移动。双神均存活到时限会狂暴，先倒一只会解除防火墙，集火另一只，在它读完狂暴前击杀。"),
    ];

    private static readonly IReadOnlyList<TeachingGuideChapter> P4Chapters =
    [
        new(
            "核心总则 · 问号反转与存魔/放出",
            "P4 凯夫卡、卡奥斯、新生艾克斯迪斯三神齐聚，全场贯穿唯一底层法则——【问号反转】：\n" +
            "• 只要BOSS读条时身上带着【红问号(假)】，他赋予的DEBUFF效果或AOE范围就会彻底反转！\n" +
            "• 凯夫卡还会施放【魔法存储】把冰/雷先存起来，稍后读条【魔法放出】释放——两次真假叠乘：【同真或同假 → 最终为真；一真一假 → 最终为假】！",
            "开场3波冰雷的空隙，用余光扫一眼两只场外BOSS读条时身上有没有红问号：\n" +
            "• 新生艾克斯迪斯【大十字1/2】：决定稍后两轮水雷、石化眼、加速度炸弹的真假。\n" +
            "分别记冰、雷存储时的真假。放出时再看问号，有问号就把两项各自反转一次，再找两种安全区的交集。",
            "零基础开荒不必死记硬背所有真假组合——本教学面板和实战大字报会自动帮你完成所有“问号反转”和“存储×放出”换算，同时告诉你为什么推导出这个结果，练几把自然就能自己心算！"),
        new(
            "开场三波冰雷 & 卡奥斯存魔",
            "P4前半段每15秒一波凯夫卡【玄乎乎魔法(冰+雷)】（蓝球真躲提示、红问号假踩提示），同时穿插卡奥斯存火/存水与新生艾克斯迪斯大十字1/2/3。",
            "盯紧凯夫卡头顶的冰/雷真假球，每波迅速跑进真冰与真雷的交集安全格，同时记下卡奥斯存火（钢铁/月环）和存水（月环/钢铁）的结果。",
            "先躲好脚下3波冰雷保证不吃伤害降低，大十字3读条结束立刻准备看自己状态栏进入【无之泛滥(鸳鸯锅)】！"),
        new(
            "大十字3 + 无之泛滥（鸳鸯锅）",
            "大十字3给每人挂2个DEBUFF：①【生者之伤(白)】或【死者之伤(黑)】；②【超越死亡】或【亚拉戈领域】。\n" +
            "随后场地劈成一黑一白两半【无之泛滥】，正中间出现2m宽即死直线【生死之境】！\n" +
            "• 大十字3真：超越死亡吃致命伤锁1血，领域尽量少受伤，累计伤害×10全屏结算。\n" +
            "• 大十字3假：超越死亡避开致命伤，领域需吃高伤，反伤为(66999−累计伤害)×10，最低为0。",
            "实战实用神结论：完全不用管大十字3有没有问号，【只看无之泛滥读条身上有没有问号】！\n" +
            "• 无问号(真)：超越死亡站同色光、亚拉戈站异色光。\n" +
            "• 有问号(假)：左右黑白光实际颜色反转（所以超越死亡改站显示异色那半边、亚拉戈改站显示同色那半边）！",
            "① 先看自己状态栏是【白伤/黑伤】+【超越死亡/亚拉戈】；\n" +
            "② 确认无之泛滥真假，站进对应实际光色的安全半场；\n" +
            "③ 铁律：严禁跨越中间2m【生死之境】即死线！吃同色掉成1血或掉1/3血都是正常解除现象，别慌！"),
        new(
            "两轮水雷（ABCD）& 加速度炸弹",
            "大十字1水雷初始51秒或76秒，大十字2为36秒或61秒。短(51/36)先、长(76/61)后，按赋予时的真假处理：\n" +
            "• 大十字为真时：【水属性压缩】= 3人分摊，【叉形闪电】= 单人8m钢铁。\n" +
            "• 大十字为假时：水雷效果互换！水变单人钢铁、雷变3人分摊！\n" +
            "• 同时穿插【加速度炸弹】：真炸弹结算时必须彻底停手静止（连普攻/读条都要停！），假炸弹结算时必须保持移动！",
            "① 看本轮大十字真假 + 自己身上是水还是雷，判断自己是【3人分摊】还是【单人钢铁】；\n" +
            "② 看自己头上有没有【加速度炸弹】及所属大十字真假；\n" +
            "③ 第2轮水雷同时凯夫卡会【存储冰封】，需按冰安全侧微偏一步！",
            "鸟野固定ABCD站位（永不乱跑）：\n" +
            "• TN组：3人分摊固定去【12点(A)】，单人钢铁固定去【3点(B)】！\n" +
            "• DPS组：3人分摊固定去【6点(C)】，单人钢铁固定去【9点(D)】！\n" +
            "• 炸弹口诀：【真停手、假移动】——真炸弹提前收武器ESC停手，假炸弹一直小碎步走动！"),
        new(
            "两轮石化眼（人前人后）",
            "每轮水雷后紧接2人头顶【诅咒之嚎(石化眼)】，判定石化视线：\n" +
            "• 大十字为真（真眼）：看向任一真眼都会被石化。持眼者别转头看另一只眼。\n" +
            "• 大十字为假（假眼）：两眼互看，另外6人面向两眼中间，让两眼都在正面！",
            "① 看自己头顶有没有亮石化眼图标；\n" +
            "② 确认本轮大十字是真眼还是假眼，决定2只眼站在人群前方还是后方！",
            "鸟野【人前人后】口诀：\n" +
            "• 真眼在后，两名持眼者并排面向 BOSS，不互看。其余六人在前，背对双眼。看角色朝向，别卡临界角度。\n" +
            "• 假眼(互看)：【2只眼站前方左右面对面互看，6人站后方面向双眼】！\n" +
            "• 第一轮按暴雷安全区定前后，第二轮 C 侧集合。靠近 BOSS 是前，靠近场边是后。看角色朝向。"),
        new(
            "混沌火/水 + 魔法放出 & 压血进P5",
            "• 第1轮石化眼后：先吃全屏AOE【究极】，随后结算前面存下的卡奥斯【混沌之炎】（全员场中放火，真火直接去第二轮水雷位，假火等月环判定后再走）。\n" +
            "• 第2轮石化眼后：同时结算卡奥斯【混沌之水】（真=月环靠内 / 假=钢铁靠外）+ 凯夫卡【魔法放出(存下的冰+雷)】！",
            "回忆（或直接看本面板算好的结果）卡奥斯火/水的最终钢铁还是月环，以及魔法放出冰+雷最终真假。",
            "混沌之水+魔法放出同时判定：先看最终水是月环(站内圈)还是钢铁(站外圈)，再直接站进内/外圈对应的冰雷交集安全格！最后全员回中吃究极AOE，将血量压至 25% 以下即可踏入最终阶段 P5！"),
    ];

    private static readonly IReadOnlyList<TeachingGuideChapter> P5Chapters =
    [
        new(
            "连续究极×4 & 魔击职能分摊",
            "• 【连续究极】：连砸4下高伤全屏魔法AOE，必须覆盖团减+奶妈连续群抬。\n" +
            "• 【魔击】：连点3轮（部分波次2轮）职能分摊——同时点1T(2人摊)+1H(2人摊)+1D(4人摊)，附带1秒魔法易伤，两组只要沾到边就会直接双吃秒杀！",
            "看到【连续究极】打完立刻各自归位到对应职能点，不要在场中乱晃，等2~3轮魔击全部落完再动。",
            "鸟野固定三堆站位（口诀 A/4/3）：\n" +
            "• 双T固定去【A点(正北)】2人分摊\n" +
            "• 双奶固定去【4点(西南)】2人分摊\n" +
            "• 4DPS固定去【3点(东南)】4人分摊\n" +
            "三点拉开足够间距，站稳不动即可无伤吃满全部魔击！"),
        new(
            "洪水（旋转直线地火 · 2穿1）",
            "场上连续刷出4波斜向直线地火，按随机顺时针或逆时针方向一格一格推进；同时每波还会点名1人发动8人分摊【混沌洪水】！所以8人必须抱团一起走位躲地火！",
            "观察第1波和第2波直线地火的落点与旋转方向（顺时针 还是 逆时针），找出1、2波都没盖到的公共安全象限。",
            "经典口诀【2穿1】：\n" +
            "① 全员8人抱团先站在第1、2波共同安全的象限（躲第1波）；\n" +
            "② 第1波爆炸特效刚一出现，8人立刻整齐沿旋转方向切入第1波刚炸过的空地（躲第2波）；\n" +
            "③ 第2波一炸立刻切入第2波位置，站定不动，抱团吃完第3、4波分摊。"),
        new(
            "癫狂交响曲（正八方 → 内3外3 → A/C）",
            "P5最密集的三连小机制，全套共3波：\n" +
            "• 第1波：双T吃【核爆】+ 随机3名非T吃【神圣】（带易伤，再吃一次神圣即死！），同时给1仇挂【顺手加个核爆(25m超大钢铁)】、2仇挂【顺手加个神圣(5m分摊)】。\n" +
            "• 第2波：双T吃【混沌核爆】分摊死刑 + 锁定离BOSS【最近的3人】再砸3发【神圣】！\n" +
            "• 第3波按第一轮拿到的状态结算。神圣 T 先挑衅，核爆 T 再去 A 场边。换仇不交换状态！",
            "① 第1波炸完立刻看自己有没有掉血/吃到神圣特效（吃过=第2波退外圈；没吃=第2波进内圈！）；\n" +
            "② 双T看自己状态栏拿了【顺手核爆】还是【顺手神圣】。",
            "鸟野【正八方】全流程：\n" +
            "• 1波站正八方：MT北、ST东北、H1西、H2南(C)、D1西南、D2东南、D3西北、D4东。\n" +
            "• 2波内3外3：1波吃过神圣的3人退【外圈(12m)】，没吃的3人贴【内圈(8m)】引导第2轮神圣！双T北侧靠拢分摊死刑，绝不进目标圈抢神圣！\n" +
            "• 2波分摊后神圣T先挑衅，换仇完成再散开。第3波：带核爆的T跑去【A点最北场边(18.5m)】，带神圣的T【稳仇在A点开无敌单吃】（防止BOSS乱跑），其余6人开疾跑去【C点(正南)】躲25m大核爆！"),
        new(
            "三星踩塔（9塔3轮 · 顺找异/逆找双）",
            "场周固定刷出冰/火/雷各3座相邻共9座塔！6人获得20秒单属性易伤（冰/火/雷各2人，不能踩自己易伤同色塔，踩即死！第3轮前易伤刚好消失），2人无易伤为【闲人】。\n" +
            "共踩3轮，每轮亮4座塔（三色各至少1座 + 其中随机1色亮2座），每座塔必须恰好2人踩！第1、3轮还会配合BOSS【二选一的灾祟】：【龙卷=10m月环(内安全)】或【地震=10m钢铁(外安全)】。",
            "① 开局看状态栏自己是【火易伤 / 冰易伤 / 雷易伤 / 无易伤闲人】；\n" +
            "② 每轮看场周亮起的4座塔，哪一种颜色亮了2座；\n" +
            "③ 第1、3轮看BOSS读条：【龙卷(风)=贴塔内半圈；地震(土)=贴塔外半圈】！",
            "鸟野万能口诀：【易伤顺找异，闲人逆找双，风内土外】！\n" +
            "• 易伤组（6人）：以与自身易伤同色的塔为12点，顺时针找异色塔——第1轮踩顺时针下一色、第2轮再顺时针下一色、第3轮易伤消失正好回踩自己原本颜色的塔！\n" +
            "• 闲人组（2人）：从A点逆时针找本轮【亮两座】的那种属性塔，踩逆时针遇到的第一座亮塔！\n" +
            "• 站塔里同时看风土：龙卷(月环)站塔内半圈靠近BOSS，地震(钢铁)站塔外半圈远离BOSS！"),
        new(
            "混沌末世（6波地火）+ 混沌涡旋",
            "• 【混沌末世】：从场北1点钟和2点钟方向轮流刷出共6波步进圆形地火（每波两排平行前进），踩到直接炸死/吃伤降。\n" +
            "• 【混沌涡旋】：第6波地火刚落地瞬间立刻点全员8人分散圆AOE，重叠即死！",
            "盯紧每波地火起手方向，找出相邻两波之间留出的安全走廊，千万别贪读条硬吃；第6波一落立刻看队友位置散开！",
            "① 对准首轮地火，先找第 1、2 波共同安全区，提前看第 3 波。第 1 波过身后，沿第 2 波方向平移到第 3 波安全区。第 2 波过身后沿第 3 波方向移到第 4 波安全区，依次类推。\n" +
            "② 第6波刚结束瞬间立刻【8人分散】：T与近战在内圈散开、奶妈与远程去外圈散开，互相拉开 8~10m 绝不重叠！"),
        new(
            "遗弃末世（最终狂暴4轮分摊）",
            "最终狂暴连招：连续4轮无读条全屏高伤AOE + 8人分摊，同时每轮会在场上永久刷出2个【破坏场地即死紫圈】（掉入/踩线即死且不可复活！）+ 1个黄圈。",
            "引导位置会影响圈位，第二轮还有随机斜点。每轮黄圈出现再动，走内侧避开紫圈，分摊结算后及时抬血。",
            "鸟野固定路线：【4点起跑，顺时针90°分摊4轮】！\n" +
            "• 第1轮：全员在【4点(西南)】起跑引导 → 顺时针去【1点(西北)】分摊；\n" +
            "• 第2轮：【1点】引导 → 顺时针去【2点(东北)】分摊；\n" +
            "• 第3轮：【2点】引导 → 顺时针去【3点(东南)】分摊；\n" +
            "• 第4轮：【3点】引导 → 顺时针回【4点(西南)】最终分摊！全程绕开紫圈，全力压榨DPS斩杀凯夫卡！"),
    ];

    // ===================== PHASE 1 LIVE LESSONS & 3D SANDBOX =====================

    private const uint FillDanger = 0x2C4654FFu;
    private const uint BorderDanger = 0xCC5060FFu;
    private const uint FillSafe = 0x1D6AE68Cu;
    private const uint BorderSafe = 0xAA74EA96u;
    private const uint FillAmber = 0x2446B8FFu;
    private const uint BorderAmber = 0xCC55DAFFu;
    private const uint FillCyan = 0x22FFD866u;
    private const uint BorderCyan = 0xCCFFD866u;

    private static readonly (PartyRole Role, float X)[] Gi1LineupSlots =
    [
        (PartyRole.ShieldHealer, -17.2f),
        (PartyRole.RegenHealer, -11.6f),
        (PartyRole.OffTank, -6.8f),
        (PartyRole.MainTank, -2.2f),
        (PartyRole.MeleeDpsA, 2.2f),
        (PartyRole.MeleeDpsB, 6.8f),
        (PartyRole.PhysRangedDps, 11.6f),
        (PartyRole.CasterDps, 17.2f),
    ];

    private static readonly PartyRole[] Gi1WestOrder =
        [PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.OffTank, PartyRole.MainTank];
    private static readonly PartyRole[] Gi1EastOrder =
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static void AddIceVisuals(List<TeachingVisual> list, bool diagonalB, bool isLie, bool includeSafe = true)
    {
        var dangerA = diagonalB ? -3f * MathF.PI / 4f : -MathF.PI / 4f;
        var dangerB = diagonalB ? MathF.PI / 4f : 3f * MathF.PI / 4f;
        list.Add(new TeachingVisual.Cone(Vector3.Zero, dangerA, MathF.PI / 4f, 20.5f, FillDanger, BorderDanger, "冰区危险"));
        list.Add(new TeachingVisual.Cone(Vector3.Zero, dangerB, MathF.PI / 4f, 20.5f, FillDanger, BorderDanger, "冰区危险"));

        if (!includeSafe) return;
        var safeA = diagonalB ? 3f * MathF.PI / 4f : -3f * MathF.PI / 4f;
        var safeB = diagonalB ? -MathF.PI / 4f : MathF.PI / 4f;
        var safeLabel = isLie ? "✓ 假冰安全(踩提示)" : "✓ 真冰安全";
        list.Add(new TeachingVisual.Cone(Vector3.Zero, safeA, MathF.PI / 4f, 20.5f, FillSafe, BorderSafe, safeLabel));
        list.Add(new TeachingVisual.Cone(Vector3.Zero, safeB, MathF.PI / 4f, 20.5f, FillSafe, BorderSafe, safeLabel));
    }

    private static void AddThunderVisuals(List<TeachingVisual> list, int realOffset, float orientation, bool isLie)
    {
        var anchors = UmadP1TeleTrouncingScenario.ThunderAnchors;
        for (var i = 0; i < anchors.Length; i++)
        {
            var real = (i + realOffset) % 2 == 0;
            var placement = anchors[i].MulX(orientation).MulRot(orientation);
            if (real)
            {
                list.Add(new TeachingVisual.Rect(
                    placement.Position, placement.Rotation, 40f, 5f,
                    FillDanger, BorderDanger, "⚡雷线危险"));
            }
            else if (isLie)
            {
                list.Add(new TeachingVisual.Rect(
                    placement.Position, placement.Rotation, 40f, 5f,
                    0x126AE68Cu, 0x8874EA96u, "✓假雷安全带"));
            }
        }
    }

    private static bool IsSafeFromIce(Vector2 q, bool diagonalB)
    {
        if (q.LengthSquared() < 0.8f) return false;
        var angle = MathF.Atan2(q.X, q.Y);
        var h1 = diagonalB ? -3f * MathF.PI / 4f : -MathF.PI / 4f;
        var h2 = diagonalB ? MathF.PI / 4f : 3f * MathF.PI / 4f;
        return AngleDiff(angle, h1) > MathF.PI / 4f && AngleDiff(angle, h2) > MathF.PI / 4f;
    }

    private static float AngleDiff(float a, float b)
    {
        var d = (a - b) % (2f * MathF.PI);
        if (d > MathF.PI) d -= 2f * MathF.PI;
        if (d < -MathF.PI) d += 2f * MathF.PI;
        return MathF.Abs(d);
    }

    private static Vector2? FindAssignedGi1Tower(UmadP1GravenImage1State g1, PartyRole role)
    {
        if (g1.IsLaserTarget(role)) return null;
        var order = IsDps(role) ? Gi1EastOrder : Gi1WestOrder;
        var towers = new List<Vector2>(2);
        var soakers = new List<PartyRole>(2);
        foreach (var r in order)
        {
            if (g1.IsLaserTarget(r))
            {
                var fallbackX = Gi1LineupSlots.First(s => s.Role == r).X;
                towers.Add(g1.GetTowerSpot(r, new Vector2(fallbackX, 0f)));
            }
            else soakers.Add(r);
        }
        var idx = soakers.IndexOf(role);
        return idx >= 0 && idx < towers.Count ? towers[idx] : null;
    }

    private static void AddUnactivatedPuddleVisuals(List<TeachingVisual> list, UmadP1GravenImage2State g2)
    {
        for (var i = 0; i < g2.R1GravityDrops.Count; i++)
        {
            var p = g2.R1GravityDrops[i];
            list.Add(new TeachingVisual.Circle(new Vector3(p.X, 0f, p.Y), 2.2f, 0x364650FFu, BorderDanger, "× 黑泥勿踩", Pulse: true, IsAnswer: false));
        }
        for (var i = 0; i < g2.R2GravityDrops.Count; i++)
        {
            var p = g2.R2GravityDrops[i];
            list.Add(new TeachingVisual.Circle(new Vector3(p.X, 0f, p.Y), 2.2f, 0x364650FFu, BorderDanger, "× 黑泥勿踩", Pulse: true, IsAnswer: false));
        }
    }

    private static void AddLiveRockRadiusCheck(List<TeachingVisual> list, PartyRole role, Vector3 playerPos, SimWorld world, UmadP1GravenImage2State g2)
    {
        var hitWho = "";
        foreach (var member in world.Party.ActiveMembers())
        {
            if (member is not ISimPartyMember seat || seat.Role == role || !member.IsAlive()) continue;
            var dx = member.Position.X - playerPos.X;
            var dz = member.Position.Z - playerPos.Z;
            if (dx * dx + dz * dz <= 36f)
            {
                hitWho = $"蹭到 {Seat(seat.Role)}!";
                break;
            }
        }
        if (string.IsNullOrEmpty(hitWho))
        {
            foreach (var p in g2.R1GravityDrops.Concat(g2.R2GravityDrops))
            {
                var dx = p.X - playerPos.X;
                var dz = p.Y - playerPos.Z;
                if (dx * dx + dz * dz <= 36f)
                {
                    hitWho = "蹭到黑泥会团灭!";
                    break;
                }
            }
        }
        var danger = !string.IsNullOrEmpty(hitWho);
        list.Add(new TeachingVisual.Circle(
            playerPos, 6.0f,
            danger ? 0x38424CFFu : 0x166AE68Cu,
            danger ? 0xFF4254FFu : BorderSafe,
            danger ? $"× 6m岩石{hitWho}" : "✓ 6m岩石安全",
            Pulse: danger,
            IsAnswer: false));
    }

    private static void AddLiveSpreadRadiusCheck(List<TeachingVisual> list, PartyRole role, Vector3 playerPos, SimWorld world, float radius, string name)
    {
        string? clipped = null;
        var rSq = radius * radius;
        foreach (var member in world.Party.ActiveMembers())
        {
            if (member is not ISimPartyMember seat || seat.Role == role || !member.IsAlive()) continue;
            var dx = member.Position.X - playerPos.X;
            var dz = member.Position.Z - playerPos.Z;
            if (dx * dx + dz * dz <= rSq)
            {
                clipped = Seat(seat.Role);
                break;
            }
        }
        var danger = clipped != null;
        list.Add(new TeachingVisual.Circle(
            playerPos, radius,
            danger ? 0x34424CFFu : 0x126AE68Cu,
            danger ? 0xFF4656FFu : BorderSafe,
            danger ? $"[警] {name}重叠 {clipped}!" : $"✓ {name}安全",
            Pulse: danger,
            IsAnswer: false));
    }

    private static Vector2 Gi3ArrowDropPoint(UmadP1TeleTrouncingState g3, PartyRole role, bool firstDrop)
    {
        var (at7, at10) = g3.ExpiryDirections(role);
        if (at7 == at10) return UmadP1FullAi.GetSameArrowSpot(at7, firstDrop);
        var active = firstDrop ? at7 : at10;
        var partner = firstDrop ? at10 : at7;
        return (active, partner) switch
        {
            (TelePortentDirection.Left, TelePortentDirection.Up) => new Vector2(12f, -12f),
            (TelePortentDirection.Up, TelePortentDirection.Left) => new Vector2(12f, -6f),
            (TelePortentDirection.Down, TelePortentDirection.Left) => new Vector2(-12f, -12f),
            (TelePortentDirection.Left, TelePortentDirection.Down) => new Vector2(-6f, -12f),
            (TelePortentDirection.Right, TelePortentDirection.Down) => new Vector2(-12f, 12f),
            (TelePortentDirection.Down, TelePortentDirection.Right) => new Vector2(-12f, 6f),
            (TelePortentDirection.Up, TelePortentDirection.Right) => new Vector2(12f, 12f),
            (TelePortentDirection.Right, TelePortentDirection.Up) => new Vector2(6f, 12f),
            _ => Vector2.Zero,
        };
    }

    private static float ArrowHeadingRad(TelePortentDirection dir) => dir switch
    {
        TelePortentDirection.Up => MathF.PI,
        TelePortentDirection.Down => 0f,
        TelePortentDirection.Right => MathF.PI / 2f,
        TelePortentDirection.Left => -MathF.PI / 2f,
        _ => 0f,
    };

    private static void AddGi3CcwSquareGuide(List<TeachingVisual> list)
    {
        const uint guideColor = 0x88FFD866u;
        list.Add(new TeachingVisual.LinkLine(new Vector3(12f, 0f, -12f), new Vector3(-12f, 0f, -12f), guideColor, "北边←左", Dashed: true));
        list.Add(new TeachingVisual.LinkLine(new Vector3(-12f, 0f, -12f), new Vector3(-12f, 0f, 12f), guideColor, "西边↓下", Dashed: true));
        list.Add(new TeachingVisual.LinkLine(new Vector3(-12f, 0f, 12f), new Vector3(12f, 0f, 12f), guideColor, "南边→右", Dashed: true));
        list.Add(new TeachingVisual.LinkLine(new Vector3(12f, 0f, 12f), new Vector3(12f, 0f, -12f), guideColor, "东边↑上", Dashed: true));
    }

    private static void AddLiveGroundArrowsWarning(List<TeachingVisual> list, IReadOnlyList<SimEventObject> activeArrows, bool warnDontTouch)
    {
        foreach (var obj in activeArrows)
        {
            if (!obj.IsAlive) continue;
            list.Add(new TeachingVisual.Circle(
                obj.Position, UmadP1FullScenario.ArrowTriggerRadius,
                warnDontTouch ? 0x264852FFu : 0x16FFD866u,
                warnDontTouch ? BorderDanger : BorderCyan,
                null,
                Pulse: false,
                IsAnswer: false));
        }
    }

    private static readonly Vector3 P1LowerStatueAnchor = new(0f, 3.5f, -35f);
    private static readonly Vector3 P1CleaveStatueMidAnchor = new(4f, 11f, -65f);
    private static readonly Vector3 P1GazeStatueMidAnchor = new(0f, 13.5f, -70f);
    private static readonly Vector3 P4NeoExdeathAnchor = new(14.142f, 4.5f, -14.142f);
    private static readonly Vector3 P4ChaosAnchor = new(-12.728f, 4.5f, -12.728f);
    private static readonly Vector3 P5NorthExaAnchor = new(0f, 1.8f, -19f);

    private static void ExplainShifted(
        MechanicTeaching t,
        float timeShift,
        float endFightTime,
        float fromFightTime,
        float duration,
        string title,
        string watchFor,
        string rule,
        Func<PartyRole, string> instruction,
        Func<PartyRole, Vector3?>? destination = null,
        Func<PartyRole, string?>? destinationLabel = null,
        Func<PartyRole, TeachingFacing?>? facing = null,
        Func<PartyRole, string?>? actionBadge = null,
        Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
        float quizRevealSeconds = 2.4f,
        Func<PartyRole, string?>? alternateNote = null,
        string principle = "",
        Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
        string? watchCue = null,
        TeachingWatchGuide? watchGuide = null)
    {
        var rawEnd = MathF.Min(endFightTime, fromFightTime + duration);
        if (rawEnd <= timeShift + 0.1f || fromFightTime >= endFightTime) return;
        var start = MathF.Max(0.2f, fromFightTime - timeShift);
        var len = rawEnd - timeShift - start;
        if (len <= 0.1f) return;
        t.ExplainRich(start, len, title, watchFor, rule, instruction, destination, destinationLabel, facing,
            actionBadge, callouts, quizRevealSeconds, alternateNote, principle, visuals, watchCue, watchGuide);
    }

    internal static void AttachP1(UmadP1FullState state, SimWorld world, IReadOnlyList<SimEventObject> activeArrows, float timeShift = 0f, float endFightTime = float.MaxValue)
    {
        var t = world.Teaching;
        t.SetOverview(OverviewForStage(1));

        const float gi2 = 78.0f;
        const float gi3 = 146.0f;
        var g1 = state.Gi1;
        var g2 = state.Gi2;
        var g3 = state.Gi3;

        void ExplainP1(
            float fromFightTime,
            float duration,
            string title,
            string watchFor,
            string rule,
            Func<PartyRole, string> instruction,
            Func<PartyRole, Vector3?>? destination = null,
            Func<PartyRole, string?>? destinationLabel = null,
            Func<PartyRole, TeachingFacing?>? facing = null,
            Func<PartyRole, string?>? actionBadge = null,
            Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
            float quizRevealSeconds = 2.4f,
            Func<PartyRole, string?>? alternateNote = null,
            string principle = "",
            Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
            string? watchCue = null,
            TeachingWatchGuide? watchGuide = null)
            => ExplainShifted(t, timeShift, endFightTime, fromFightTime, duration, title, watchFor, rule, instruction,
                destination, destinationLabel, facing, actionBadge, callouts, quizRevealSeconds, alternateNote,
                principle, visuals, watchCue, watchGuide);

        // Opener + Vicious Destruction
        ExplainP1(
            0.5f, 24.5f,
            "P1 开场 · 恶狠狠毁荡（双连扇形死刑）",
            watchGuide: new TeachingWatchGuide(
                "看凯夫卡读条「恶狠狠毁荡」与北侧主T朝向（第2下无预警！）",
                "第一刀后换仇，同一T连吃两刀120°扇形死刑；非T全程稳站BOSS正南背后",
                WatchAnchorKind.Boss, AnchorTag: "看BOSS读条与正面"),
            watchFor: "盯BOSS读条【恶狠狠毁荡】与双T面向（第1下劈一仇，紧接着无预警第2下劈二仇！）。",
            rule: "鸟野双T固定将BOSS拉在北侧面向A点吃死刑，其余6人全程待在BOSS南侧背后安全输出。",
            instruction: role => role == state.Vicious1Tank
                ? $"你是主吃死刑T({Seat(role)})：保持BOSS面向正北(A点)背对人群，读条结束前开{(state.EarlyImmunity ? "无敌" : "重减伤")}连吃两刀。另一T挑衅后你变二仇，保持原位！"
                : IsTank(role)
                    ? $"{Seat(role)}避开正面，第一刀后立刻挑衅，让{Seat(state.Vicious1Tank)}变二仇连吃两刀，别把正面带进人群！"
                    : $"你是{Seat(role)}：始终站在BOSS正南身后输出与治疗，绝不跨过BOSS正面吃 120° 扇形死刑。",
            actionBadge: role => IsTank(role) ? "[死刑] 恶狠狠毁荡 · 第一刀后换仇，同一T连吃两刀120°死刑" : "恶狠狠毁荡 · 稳站BOSS南侧背后",
            principle: "【恶狠狠毁荡】会对一仇、二仇连劈两次 120° 魔法大扇形死刑（第2次没有读条预警），任何非T站在BOSS正面都会被瞬间劈死。",
            visuals: (_, _, w) =>
            {
                var tankPos = w.Party.Get(state.Vicious1Tank)?.Position ?? new Vector3(0f, 0f, -6f);
                var heading = MathF.Atan2(tankPos.X, tankPos.Z);
                return
                [
                    new TeachingVisual.Cone(Vector3.Zero, heading, MathF.PI / 3f, 22f, FillDanger, BorderDanger, "120° 死刑扇形 · 非T远离", IsAnswer: false),
                ];
            });

        // Gi1: Tether KB + Fire/Ice 1 Prep
        var ice1SafeDesc = g1.Ice1DiagonalB ? "东北(NE)与西南(SW)" : "西北(NW)与东南(SE)";
        var ice1TruthText = g1.Ice1IsLie ? "红问号=假（地面提示反而是安全区，必须踩进去！）" : "蓝球=真（躲开地面扇形提示）";
        var fire1TruthText = g1.Fire1IsLie
            ? $"红问号=假（头顶显示{(g1.Fire1ShowsStackIcon ? "分摊" : "分散")}，实际反转成【{(g1.Fire1IsStack ? "4人分摊" : "8人分散")}】！）"
            : $"蓝球=真（按头顶提示执行【{(g1.Fire1IsStack ? "4人分摊" : "8人分散")}】）";
        var gi1BossTruthTag =
            $"火:{(g1.Fire1IsLie ? "红?=假→" : "蓝=真→")}{(g1.Fire1IsStack ? "分摊" : "分散")} ｜ 冰:{(g1.Ice1IsLie ? "红?=假(踩提示!)" : "蓝=真(躲提示)")}";

        ExplainP1(
            26.0f, 10.6f,
            "1神像 · 连线击退 + 冰火预判",
            watchGuide: new TeachingWatchGuide(
                "①看自己有无连向场北神像的线 ②看凯夫卡头顶球(蓝真/红假)与地面冰扇形",
                "TH 西 / DPS 东。看北神像连线，先确定冰安全区，再按火真假判断分摊或分散",
                WatchAnchorKind.SelfStatus, AnchorTag: "看自身连线 + 冰火真假球"),
            watchFor: $"确认自己是否被北神像连线。看元素环，火={fire1TruthText}，冰={ice1TruthText}。",
            rule: "TH 左、DPS 右。以北神像为击退源，落点会向外偏。北半场靠北起步，南半场从中线附近借击退落位。",
            instruction: role =>
            {
                var side = IsDps(role) ? "东(右)半场" : "西(左)半场";
                var myQuad = g1.Ice1DiagonalB
                    ? (IsDps(role) ? "右上东北(NE)" : "左下西南(SW)")
                    : (IsDps(role) ? "右下东南(SE)" : "左上西北(NW)");
                var kb = g1.IsTethered(role)
                    ? "有线，先留出北侧起步空间，落地后补到自己的位置。"
                    : "你没被连线→不会被击退，直接站进安全象限高亮位！";
                return $"现场推导：冰安全在对角【{ice1SafeDesc}】→ {Seat(role)}属{side}所以去【{myQuad}】；火最终为【{(g1.Fire1IsStack ? "4人分摊" : "8人分散")}】。{kb}";
            },
            destinationLabel: role => g1.IsTethered(role) ? $"{Seat(role)} 预击退位" : $"{Seat(role)} 安全位",
            actionBadge: role =>
                $"{(g1.Fire1IsLie ? "[假]火→" : "[真]火→")}{(g1.Fire1IsStack ? "4人分摊" : "8人分散")}  {(g1.Ice1IsLie ? "[假]冰踩提示" : "[真]冰躲提示")}" +
                (g1.IsTethered(role) ? " · 你吃击退" : ""),
            callouts: role =>
            {
                var thQuad = g1.Ice1DiagonalB ? new Vector3(-9f, 0f, 9f) : new Vector3(-9f, 0f, -9f);
                var dpsQuad = g1.Ice1DiagonalB ? new Vector3(9f, 0f, -9f) : new Vector3(9f, 0f, 9f);
                return
                [
                    new TeachingCallout(new Vector3(0f, 0f, 0f), gi1BossTruthTag, g1.Fire1IsLie || g1.Ice1IsLie ? ColorCoral : ColorCyan, 3.8f, IsAnswer: true),
                    new TeachingCallout(thQuad, "TH安全象限", IsDps(role) ? ColorCyan : ColorGreen, 1.4f, IsAnswer: true),
                    new TeachingCallout(dpsQuad, "DPS安全象限", IsDps(role) ? ColorGreen : ColorCyan, 1.4f, IsAnswer: true),
                ];
            },
            alternateNote: role => g1.IsTethered(role)
                ? "换点名：若没被连线则不会击退，直接站进本半场安全象限；若火球真假反转，分摊与分散互换。"
                : "若被北神像连线，先为向南偏外的击退留空间，再调整到位。",
            principle: "北神像连线会把被连的4人向南击退约10m，紧接着结算【冰火】（蓝球=真按提示，红问号=假反着来）。必须提前借击退落进真冰安全象限，再处理真/假火！",
            visuals: (role, _, _) =>
            {
                var list = new List<TeachingVisual>(6);
                AddIceVisuals(list, g1.Ice1DiagonalB, g1.Ice1IsLie);
                if (g1.IsTethered(role))
                {
                    list.Add(new TeachingVisual.KnockbackPreview(
                        new Vector3(0f, 0f, -44f),
                        10.0f,
                        FixedFromOrigin: true,
                        ClampRadius: 18.5f,
                        landing =>
                        {
                            var safeIce = IsSafeFromIce(landing, g1.Ice1DiagonalB);
                            var rightSide = IsDps(role) ? landing.X >= -0.5f : landing.X <= 0.5f;
                            if (safeIce && rightSide) return (true, "✓ 击退落进本侧安全象限");
                            if (!safeIce) return (false, "× 击退会落进冰区！调整位置");
                            return (false, "× 偏去对面半场了！");
                        }));
                }
                return list;
            });

        // Gi1: Fire/Ice 1 Resolve
        ExplainP1(
            36.6f, 2.9f,
            "1神像 · 冰火结算",
            watchGuide: new TeachingWatchGuide(
                "击退落地核对：地面冰安全象限 + 火最终形态（蓝球按图标 / 红问号反转）",
                "火分摊=同半场4人靠BOSS抱团 ｜ 火分散面向BOSS，MT组左、ST组右，近内远外",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看地面冰象限与火形态"),
            watchFor: $"击退刚落完！盯紧冰安全象限【{ice1SafeDesc}】与火最终形态【{(g1.Fire1IsStack ? "4人分摊" : "8人分散")}】。",
            rule: "分摊=同半场4人靠BOSS抱团；分散面向BOSS，左侧MT/H1/D1/D3，右侧ST/H2/D2/D4。T和近战靠内，奶和远程靠外。",
            instruction: role => g1.Fire1IsStack
                ? $"击退落地→{Seat(role)}保持在{(IsDps(role) ? "东(右)" : "西(左)")}安全象限内，立刻与同半场3队友【4人抱团分摊】！"
                : $"{Seat(role)}面向BOSS，站{(UmadP1GravenImage2State.IsLightParty1(role) ? "左" : "右")}{(IsTank(role) || role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB ? "内" : "外")}侧高亮位，避开冰扇形与队友。",
            destinationLabel: role => g1.Fire1IsStack ? "4人分摊位" : $"{Seat(role)} 分散位",
            actionBadge: _ => g1.Fire1IsStack ? "[火] 4人抱团分摊 · 别踩红冰区" : "[火] 8人分散 · 别重叠也别踩红冰区",
            callouts: _ => [new TeachingCallout(Vector3.Zero, gi1BossTruthTag, g1.Fire1IsLie || g1.Ice1IsLie ? ColorCoral : ColorCyan, 3.8f, IsAnswer: true)],
            principle: "冰扇形打对角两象限（踩中吃伤害降低），同时结算火分摊（少人秒杀）或火分散（重叠秒杀）。",
            visuals: (role, playerPos, w) =>
            {
                var list = new List<TeachingVisual>(6);
                AddIceVisuals(list, g1.Ice1DiagonalB, g1.Ice1IsLie);
                if (!g1.Fire1IsStack)
                    AddLiveSpreadRadiusCheck(list, role, playerPos, w, 5.0f, "火分散");
                return list;
            });

        // Gi1: Wave Cannon Laser Lineup
        ExplainP1(
            39.5f, 4.3f,
            "1神像 · 波动炮直线激光排队",
            watchGuide: new TeachingWatchGuide(
                "看场北下神像的 4 道直线激光瞄准了谁（别只盯中场BOSS！）",
                "东西一字排开：西侧外→内 H2-H1-ST-MT ｜ 东侧内→外 D1-D2-D3-D4",
                WatchAnchorKind.WorldPoint, WorldAnchor: P1LowerStatueAnchor, AnchorTag: "看场北下神像激光"),
            watchFor: "下神像瞄准随机 2TH + 2DPS 射出4道直线激光！激光落点立刻会刷出爆炸塔。",
            rule: "鸟野横向一字排开：西半场外→内【H2-H1-ST-MT】，东半场内→外【D1-D2-D3-D4】，互不穿糖葫芦且方便同侧补塔。",
            instruction: role => g1.IsLaserTarget(role)
                ? $"先站进{Seat(role)}横向排队高亮位！推导：本轮你会被激光照到（脚下生塔+得易伤），激光一落立刻退向塔南侧别抢踩塔！"
                : $"先站进{Seat(role)}横向排队高亮位！推导：本轮你没吃激光（无易伤），激光一落马上准备补踩同侧队友留下的爆炸塔！",
            destinationLabel: role => $"{Seat(role)} 激光排队位",
            actionBadge: role => g1.IsLaserTarget(role) ? "[激光] 横排站位 · 本轮你吃激光(稍后退南)" : "[激光] 横排站位 · 本轮你无易伤(稍后补塔)",
            alternateNote: role => g1.IsLaserTarget(role)
                ? "换点名：若你没吃激光（无易伤），激光落完立刻补踩同半场队友留下的火塔。"
                : "换点名：若你吃了激光（带易伤），脚下生塔后必须立刻退向南侧，带易伤踩塔会暴毙。",
            principle: "4道直线激光【波动炮】打中目标会附带易伤并在脚下生成爆炸塔；排成横向一字既防止多人被同一道激光穿死，又让每座塔位置清晰不重叠。",
            visuals: (role, _, _) =>
            {
                var list = new List<TeachingVisual>(9);
                list.Add(new TeachingVisual.LinkLine(new Vector3(-18.5f, 0f, 0f), new Vector3(18.5f, 0f, 0f), 0x66FFD866u, null, Dashed: true, IsAnswer: false));
                foreach (var (slotRole, x) in Gi1LineupSlots)
                {
                    var mine = slotRole == role;
                    list.Add(new TeachingVisual.Circle(
                        new Vector3(x, 0f, 0f),
                        mine ? 1.25f : 0.9f,
                        mine ? FillSafe : 0x16FFD866u,
                        mine ? BorderSafe : 0x88FFD866u,
                        mine ? $"[{Seat(slotRole)}]" : Seat(slotRole),
                        Pulse: mine,
                        IsAnswer: !mine));
                }
                return list;
            });

        // Gi1: Tower Soak
        ExplainP1(
            43.8f, 3.6f,
            "1神像 · 补踩爆炸塔",
            watchGuide: new TeachingWatchGuide(
                "看自己脚下是否生出火塔（吃激光带易伤不能踩塔！）",
                "无易伤者立刻补踩本半场火塔（每塔1人）｜ 吃激光带易伤者退向塔南侧避让",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看本半场火塔与自身易伤"),
            watchFor: "看刚才谁吃了激光！吃激光的4人脚下升起火塔且带易伤，未吃激光的4人无易伤。",
            rule: "每座爆炸塔必须由同半场未吃激光的队友补踩（每塔至少1人），吃激光者退向塔南侧避让。",
            instruction: role => g1.IsLaserTarget(role)
                ? $"{Seat(role)}：你刚吃了激光带易伤→绝对不能踩塔！立刻退到塔南侧高亮安全位！"
                : $"{Seat(role)}：你无易伤→立刻踩进高亮【爆炸塔】并站稳直到爆炸判定完成！",
            destinationLabel: role => g1.IsLaserTarget(role) ? "退离塔(有易伤)" : "踩进爆炸塔!",
            actionBadge: role => g1.IsLaserTarget(role) ? "[警] 带易伤 · 退去塔南侧绝不踩塔！" : "[塔] 无易伤 · 沿绿线踩进你的爆炸塔！",
            callouts: _ => [],
            principle: "每座爆炸塔漏踩会触发全屏大爆炸团灭；而刚吃激光的人身上带易伤，抢踩塔会直接被炸死，必须由同组无易伤闲人补位。",
            visuals: (role, playerPos, _) =>
            {
                var list = new List<TeachingVisual>(6);
                var myTower = FindAssignedGi1Tower(g1, role);
                var iAmLaser = g1.IsLaserTarget(role);
                for (var i = 0; i < g1.LaserTargets.Count; i++)
                {
                    var lr = g1.LaserTargets[i];
                    var fallbackX = Gi1LineupSlots.First(s => s.Role == lr).X;
                    var spot = g1.GetTowerSpot(lr, new Vector2(fallbackX, 0f));
                    var spot3 = new Vector3(spot.X, 0f, spot.Y);
                    var isMine = myTower.HasValue && Vector2.DistanceSquared(myTower.Value, spot) < 0.25f;
                    if (isMine)
                    {
                        list.Add(new TeachingVisual.Circle(spot3, 4.0f, FillSafe, BorderSafe, "✓ 你的爆炸塔! 踩进去", Pulse: true));
                        list.Add(new TeachingVisual.LinkLine(playerPos, spot3, ColorGreen, "去踩这座塔", Dashed: true));
                    }
                    else
                    {
                        list.Add(new TeachingVisual.Circle(
                            spot3, 4.0f,
                            iAmLaser ? FillDanger : 0x1646B8FFu,
                            iAmLaser ? BorderDanger : 0x8855DAFFu,
                            iAmLaser ? "× 带易伤别踩!" : "队友塔",
                            Pulse: false,
                            IsAnswer: !iAmLaser));
                    }
                }
                return list;
            });

        // Gi1: Trap 1 Stack/Pass
        ExplainP1(
            47.4f, 3.8f,
            "1神像 · 连环环陷阱（第1次传毒）",
            watchGuide: new TeachingWatchGuide(
                "看状态栏 5 秒红毒【连环环陷阱】在谁身上（TH西 / DPS东分组）",
                "1毒站外侧(±7m)不动，无毒3队友贴毒内侧(±5.2m)4人分摊并被弹去对面半场",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏 5 秒红毒"),
            watchFor: "看状态栏！随机 1TH + 1DPS 获得5秒红毒【连环环陷阱】，倒计时结束触发4人分摊并向对面半场击退！",
            rule: "鸟野继续【TH西 / DPS东】：毒持有者站外侧(±7m)原地不动，同组3无毒队友紧贴内侧(±5.2m)一起分摊并被弹飞去对面半场！",
            instruction: role =>
            {
                var holder = role == (IsDps(role) ? g1.Trap1Dps : g1.Trap1Support);
                return holder
                    ? $"推导：{Seat(role)}是【1毒持有者】→ 站在{(IsDps(role) ? "东(右)" : "西(左)")}侧靠外高亮位不动，让3队友站你内侧分摊传毒！"
                    : $"推导：{Seat(role)}无毒→ 紧贴本侧毒持有者【内侧】4人抱团，倒计时一到你会被击退弹飞到{(IsDps(role) ? "西(左)" : "东(右)")}半场！";
            },
            destinationLabel: role => role == (IsDps(role) ? g1.Trap1Dps : g1.Trap1Support) ? "1毒站外侧" : "无毒站内侧吃击退",
            actionBadge: role => role == (IsDps(role) ? g1.Trap1Dps : g1.Trap1Support)
                ? "[1毒] 你是1毒 · 站外侧不动等队友分摊"
                : "[击退] 无毒贴内侧 · 4人分摊飞去对面半场",
            alternateNote: role => role == (IsDps(role) ? g1.Trap1Dps : g1.Trap1Support)
                ? "换点名：若你无毒，要紧贴本侧毒持有者内侧(±5.2m)4人分摊，并吃击退飞向对面半场。"
                : "换点名：若你是1毒，站在同半场靠外(±7m)原地不动（自己不受伤害也不飞），等3队友贴内侧分摊。",
            principle: "【连环环陷阱】是进真P3的3次必做解谜之一！结算需4人分摊（少人秒杀且断解谜），毒持有人自身免疫击退与伤害，3名队友站在内侧分摊并接下新毒、被弹去对面半场。",
            visuals: (role, _, w) =>
            {
                var list = new List<TeachingVisual>(5);
                var myHolderRole = IsDps(role) ? g1.Trap1Dps : g1.Trap1Support;
                var holderPos = w.Party.Get(myHolderRole)?.Position ?? new Vector3(IsDps(role) ? 7f : -7f, 0f, 0f);
                var isHolder = role == myHolderRole;
                list.Add(new TeachingVisual.Circle(holderPos, 1.4f, FillAmber, BorderAmber, $"[毒] 1毒({Seat(myHolderRole)})", Pulse: true, IsAnswer: false));
                if (!isHolder)
                {
                    list.Add(new TeachingVisual.KnockbackPreview(
                        holderPos,
                        14.0f,
                        FixedFromOrigin: false,
                        ClampRadius: 25f,
                        landing =>
                        {
                            var onArena = landing.Length() < 18.8f;
                            var rightSide = IsDps(role) ? landing.X < -1.0f : landing.X > 1.0f;
                            if (onArena && rightSide) return (true, "✓ 安全弹去对面半场");
                            if (!onArena) return (false, "× 会被弹下场！立刻站到毒内侧");
                            return (false, "× 方向反了！站到毒靠中场内侧");
                        }));
                }
                return list;
            });

        // Gi1: Magic 2 (Thunder + Ice)
        var ice2SafeDesc = g1.Ice2DiagonalB ? "东北(NE)/西南(SW)" : "西北(NW)/东南(SE)";
        var gi1Magic2TruthTag =
            $"雷:{(g1.ThunderIsLie ? "红?=假(踩线!)" : "蓝=真(躲线)")} ｜ 冰:{(g1.Ice2IsLie ? "红?=假(踩扇!)" : "蓝=真(躲扇)")}";
        ExplainP1(
            51.2f, 4.4f,
            "1神像 · 冰雷躲避",
            watchGuide: new TeachingWatchGuide(
                "传毒落地立刻抬头看凯夫卡头顶【冰雷】蓝球/红问号与斜雷线",
                "蓝真躲提示、红假踩提示；不必跨半场，在落地半场就近进冰+雷交集安全格",
                WatchAnchorKind.Boss, AnchorTag: "看凯夫卡头顶(冰雷)"),
            watchFor: $"击退刚落地立刻抬头看BOSS头顶【冰雷】：雷={(g1.ThunderIsLie ? "红问号=假→必须踩进斜直线提示里！" : "蓝球=真→躲开斜直线提示")}；冰={(g1.Ice2IsLie ? "红问号=假→必须踩进扇形提示里！" : "蓝球=真→躲开扇形提示")}。",
            rule: "不用跨半场！落地在哪个半场，就在当前半场直接找离你最近的【真冰安全象限 + 真雷安全通道】交集格。",
            instruction: role =>
            {
                var holder = role == (IsDps(role) ? g1.Trap1Dps : g1.Trap1Support);
                var landSide = (IsDps(role) && holder) || (!IsDps(role) && !holder) ? "东(右)" : "西(左)";
                return $"推导：{Seat(role)}传毒后落在{landSide}半场，真冰安全区在【{ice2SafeDesc}】、真雷={(g1.ThunderIsLie ? "踩进线提示" : "躲开线提示")} → 立刻跑进本半场高亮交集格！";
            },
            destinationLabel: _ => "冰雷交集安全格",
            actionBadge: _ => $"{(g1.ThunderIsLie ? "[假]雷踩线" : "[真]雷躲线")}  {(g1.Ice2IsLie ? "[假]冰踩扇" : "[真]冰躲扇")} · 就近进安全格",
            callouts: _ => [new TeachingCallout(Vector3.Zero, gi1Magic2TruthTag, g1.ThunderIsLie || g1.Ice2IsLie ? ColorCoral : ColorCyan, 3.8f, IsAnswer: true)],
            alternateNote: _ => "分辨冰环和雷环：蓝球躲提示、红问号踩提示；传毒落地哪边就在哪边就近躲，绝不要横穿中场浪费跑路时间。",
            principle: "1传毒击退落地后无缝衔接【冰雷】：斜45°平行双雷线与对角冰扇形同判，踩中任意真AOE都会吃高伤+伤害降低。",
            visuals: (_, _, _) =>
            {
                var list = new List<TeachingVisual>(6);
                AddIceVisuals(list, g1.Ice2DiagonalB, g1.Ice2IsLie, includeSafe: false);
                AddThunderVisuals(list, g1.ThunderRealOffset, g1.ThunderOrientation, g1.ThunderIsLie);
                return list;
            });

        // Gi1: Raidwide + Overdrive
        ExplainP1(
            55.6f, 22.0f,
            "1神像收尾 · 制裁之光 & 超驱动×3",
            watchGuide: new TeachingWatchGuide(
                "看读条「制裁之光」全屏AOE，以及随后无预警瞬发三连「超驱动」",
                "回中吃群减抬血；AOE后主吃T去北侧吃三连超驱动，其余7人留南侧远离主T",
                WatchAnchorKind.Boss, AnchorTag: "看制裁之光与北侧主T"),
            watchFor: "先看读条【制裁之光】全屏AOE，AOE打完立刻防BOSS对一仇瞬发三连【超驱动】死刑！",
            rule: "全员回场中集合吃群减与抬血；AOE后主吃T去北偏西单吃三连超驱动，其余7人留在BOSS南侧防吃溅射。",
            instruction: role => role == state.Overdrive1Tank
                ? $"你是超驱动主吃T({Seat(role)})：吃完【制裁之光】立刻把BOSS拉去北偏西，开重减伤单吃瞬发三连【超驱动】！"
                : $"{Seat(role)}：先回中吃【制裁之光】奶与减伤，AOE后立刻退到BOSS南侧输出，远离北侧吃三连超驱动的T！",
            actionBadge: role => role == state.Overdrive1Tank ? "[死刑] 制裁之光 → 北偏西开重减吃三连超驱动" : "回中吃制裁之光 → 留南侧远离主T",
            principle: "【制裁之光】为全屏高伤魔法AOE；随后的【超驱动】无读条瞬发连砸一仇3次范围死刑，贴近主T会被直接溅射秒杀。");

        // Gi2: Round 1 Gravity + Ice
        var gi2IceTag = $"扩大大冰封:{(g2.IceIsLie ? "红?=假(踩扇形提示!)" : "蓝=真(躲扇形提示)")}";
        ExplainP1(
            gi2 + 0.4f, 10.4f,
            "2神像 · 第1轮外圈黑泥 + 扩大大冰封",
            watchGuide: new TeachingWatchGuide(
                "①看自己连线连向高左(重力泥)还是低右(岩石弹) ②看凯夫卡大冰封蓝真/红假",
                "1外2内：MT组(MT/H1/D1/D3)北外、ST组(ST/H2/D2/D4)南外按冰微偏放泥，落地即撤",
                WatchAnchorKind.SelfStatus, AnchorTag: "看自身连线(高左重力/低右岩石)"),
            watchFor: $"①看【扩大大冰封】={(g2.IceIsLie ? "红问号=假→踩进扇形提示！" : "蓝球=真→躲开扇形提示")}；②看自己身上的线：连高左神像=【重力弹(留黑泥)】，连低右神像=【岩石弹(稍后四角单炸)】。",
            rule: "鸟野【MT组北、ST组南，1外2内】：MT组(MT/H1/D1/D3)去A北最外场边、ST组(ST/H2/D2/D4)去C南最外场边，按冰安全侧微偏抱团放外圈黑泥！",
            instruction: role =>
            {
                var lp1 = UmadP1GravenImage2State.IsLightParty1(role);
                var isGrav = g2.IsR1Gravity(role);
                var dir = lp1 ? (g2.IceDiagonalB ? "北边偏东(A右)" : "北边偏西(A左)") : (g2.IceDiagonalB ? "南边偏西(C左)" : "南边偏东(C右)");
                return $"推导：{Seat(role)}属{(lp1 ? "MT组→去北(A)最外场边" : "ST组→去南(C)最外场边")}，按冰真假偏移至【{dir}】！本轮你连【{(isGrav ? "高左重力弹：4人分摊留外泥，一落立刻回BOSS脚下！" : "低右岩石弹：先一起分摊完黑泥，一落立刻跑去四角单炸！")}】";
            },
            destinationLabel: role => UmadP1GravenImage2State.IsLightParty1(role) ? "MT组北外放泥" : "ST组南外放泥",
            actionBadge: role =>
                $"{(UmadP1GravenImage2State.IsLightParty1(role) ? "MT组北(A)最外边" : "ST组南(C)最外边")} · {(g2.IceIsLie ? "[假]冰踩提示" : "[真]冰躲提示")} · {(g2.IsR1Gravity(role) ? "你连重力" : "稍后你炸岩石")}",
            callouts: _ => [new TeachingCallout(Vector3.Zero, gi2IceTag, g2.IceIsLie ? ColorCoral : ColorCyan, 3.8f, IsAnswer: true)],
            alternateNote: role => g2.IsR1Gravity(role)
                ? "换点名：若你连到低右【岩石弹】，黑泥一落地必须立刻冲去四角分散，绝不能留在BOSS脚下炸队友或黑泥。"
                : "换点名：若你连到高左【重力弹】，黑泥一落地就缩回BOSS南北脚下集中，把四角空地全让给岩石弹队友。",
            principle: "高左神像的【重力弹】是2人分摊紫圈（可重叠4人合吃），落地后留下【未激活黑泥】——在2传毒前碰到黑泥会直接团灭！所以第1轮紧贴南北最外场边放泥，把场内空间留出来。",
            visuals: (role, _, _) =>
            {
                var list = new List<TeachingVisual>(6);
                AddIceVisuals(list, g2.IceDiagonalB, g2.IceIsLie);
                var northX = g2.IceDiagonalB ? 1.2f : -1.2f;
                var lp1 = UmadP1GravenImage2State.IsLightParty1(role);
                list.Add(new TeachingVisual.Circle(new Vector3(northX, 0f, -18.8f), 1.8f, lp1 ? FillSafe : FillCyan, lp1 ? BorderSafe : BorderCyan, "MT组北外放泥", Pulse: lp1));
                list.Add(new TeachingVisual.Circle(new Vector3(-northX, 0f, 18.8f), 1.8f, !lp1 ? FillSafe : FillCyan, !lp1 ? BorderSafe : BorderCyan, "ST组南外放泥", Pulse: !lp1));
                return list;
            });

        // Gi2: Round 1 Rock Spread
        ExplainP1(
            gi2 + 10.8f, 4.1f,
            "2神像 · 第1轮岩石弹四角分散",
            watchGuide: new TeachingWatchGuide(
                "外圈黑泥刚落(碰即团灭)！核对自己是否低右岩石弹连线",
                "岩石组4人立刻去四角单炸(6m圆绝不蹭人或黑泥) ｜ 重力组缩回BOSS南北脚下",
                WatchAnchorKind.ArenaEdge, AnchorTag: "避开外圈黑泥 · 岩石去四角"),
            watchFor: "外圈黑泥刚落地（千万别回踩！），低右连线的4名【岩石弹】即将爆炸！",
            rule: "岩石弹(6m圆)炸到任何队友或黑泥都会立刻团灭！岩石组立刻去四角分散，重力组缩回BOSS南北脚下。",
            instruction: role => !g2.IsR1Gravity(role)
                ? $"推导：{Seat(role)}是第1轮【岩石弹】→ 立刻跑去高亮【四角单人位】，远离队友且远离南北场边刚放的黑泥！"
                : $"推导：{Seat(role)}是重力组（不炸岩石弹）→ 立刻缩回BOSS脚下安全区，远离四角岩石弹队友，绝不回踩黑泥！",
            destinationLabel: role => !g2.IsR1Gravity(role) ? $"{Seat(role)} 岩石四角位" : "重力组靠BOSS",
            actionBadge: role => !g2.IsR1Gravity(role) ? "[岩] 岩石弹去四角！绿圈不蹭人/泥才安全" : "重力组缩回BOSS脚下 · 避开黑泥与四角",
            principle: "【岩石弹】是以4名低右连线者为中心的 6m 爆炸，只要波及任何一名队友或任何一滩南北黑泥都会直接触发全屏团灭！",
            visuals: (role, playerPos, w) =>
            {
                var list = new List<TeachingVisual>(6);
                AddUnactivatedPuddleVisuals(list, g2);
                if (!g2.IsR1Gravity(role))
                    AddLiveRockRadiusCheck(list, role, playerPos, w, g2);
                return list;
            });

        // Gi2: TB2 + Cleave 1
        ExplainP1(
            gi2 + 14.9f, 9.8f,
            "2神像 · 恶狠狠毁荡 & 神像半场刀 1",
            watchGuide: new TeachingWatchGuide(
                "抬头看场北高空神像左右哪边亮大光球！（同时避开BOSS正面死刑）",
                "左紫球劈西半场 → 去东躲 ｜ 右黄球劈东半场 → 去西躲（切忌回踩南北黑泥）",
                WatchAnchorKind.WorldPoint, WorldAnchor: P1CleaveStatueMidAnchor, AnchorTag: "抬头看场北神像左右光球"),
            watchFor: "①先处理双T扇形死刑【恶狠狠毁荡】；②紧盯场北神像亮起的大光球：【左紫球打西半场 → 去东躲；右黄球打东半场 → 去西躲】！",
            rule: $"本把神像亮【{(g2.Cleave1EastUnsafe ? "右黄球 → 打东半场" : "左紫球 → 打西半场")}】→ 全员躲去【{(g2.Cleave1EastUnsafe ? "西(左)半场" : "东(右)半场")}】，同时切忌踩到南北外圈黑泥！",
            instruction: role =>
            {
                var safeSide = g2.Cleave1EastUnsafe ? "西(左)半场" : "东(右)半场";
                var tb = role == state.Vicious2Tank ? $"先在北侧开{(state.EarlyImmunity ? "重减伤" : "无敌")}连吃两刀，再" : IsTank(role) ? "第一刀后挑衅让原一仇连吃两刀，并" : "避开北侧BOSS正面死刑扇形，";
                return $"推导：看到{(g2.Cleave1EastUnsafe ? "右黄球(打东)" : "左紫球(打西)")} → {Seat(role)}{tb}立刻躲进【{safeSide}】安全位（远离南北场边黑泥）！";
            },
            destinationLabel: _ => g2.Cleave1EastUnsafe ? "躲西(左)半场" : "躲东(右)半场",
            actionBadge: _ => g2.Cleave1EastUnsafe ? "[黄] 右黄球劈东半场 → 立刻躲西(左)半场！" : "[紫] 左紫球劈西半场 → 立刻躲东(右)半场！",
            callouts: _ => [],
            alternateNote: _ => "记住光球口诀：【左紫打西 → 去东躲；右黄打东 → 去西躲】，躲半场刀时小心脚下南北黑泥。",
            principle: "场北神像左右两侧光球对应半场一刀切：左紫球劈西半场、右黄球劈东半场，吃中直接重伤+伤害降低，且此时第1轮南北外圈黑泥仍不可触碰。",
            visuals: (_, _, _) =>
            {
                var list = new List<TeachingVisual>(6);
                var dangerHeading = g2.Cleave1EastUnsafe ? MathF.PI / 2f : -MathF.PI / 2f;
                list.Add(new TeachingVisual.Cone(Vector3.Zero, dangerHeading, MathF.PI / 2f, 20.5f, FillDanger, BorderDanger, g2.Cleave1EastUnsafe ? "东半场危险!" : "西半场危险!"));
                list.Add(new TeachingVisual.Cone(Vector3.Zero, -dangerHeading, MathF.PI / 2f, 20.5f, 0x126AE68Cu, 0x6674EA96u, g2.Cleave1EastUnsafe ? "✓ 安全西半场" : "✓ 安全东半场"));
                AddUnactivatedPuddleVisuals(list, g2);
                return list;
            });

        // Gi2: Round 2 Inner Gravity
        ExplainP1(
            gi2 + 24.7f, 4.7f,
            "2神像 · 第2轮内圈黑泥（1外2内）",
            watchGuide: new TeachingWatchGuide(
                "看第2轮神像连线（重新确认重力或岩石，避开外圈旧泥）",
                "1外2内：MT组北内(A内)、ST组南内(C内)4人抱团放内圈泥，落地立刻撤离",
                WatchAnchorKind.SelfStatus, AnchorTag: "重新确认第2轮连线"),
            watchFor: "第2轮神像连线出现（按本轮连线判断重力或岩石，可能与第1轮相同）！第1轮外圈黑泥还在南北场边，绝不能踩进去！",
            rule: "口诀【1外2内】：MT组去北偏内(A内)、ST组去南偏内(C内)4人抱团放第2轮内圈黑泥，落地立刻撤离！",
            instruction: role =>
            {
                var lp1 = UmadP1GravenImage2State.IsLightParty1(role);
                var isGrav = g2.IsR2Gravity(role);
                return $"推导：第2轮放内圈→{Seat(role)}去{(lp1 ? "北侧内圈(A内)" : "南侧内圈(C内)")}（绝不踩外圈旧泥）！你本轮连【{(isGrav ? "高左重力弹：放完内泥回BOSS脚下" : "低右岩石弹：放完内泥立刻去四角散开")}】！";
            },
            destinationLabel: role => UmadP1GravenImage2State.IsLightParty1(role) ? "MT组北内放泥" : "ST组南内放泥",
            actionBadge: role => $"{(UmadP1GravenImage2State.IsLightParty1(role) ? "MT组北内(A内)放泥" : "ST组南内(C内)放泥")} · {(g2.IsR2Gravity(role) ? "你连重力" : "稍后你炸岩石")}",
            principle: "第2轮同样由高左神像放黑泥，但第1轮外圈黑泥还在南北场边，所以第2轮缩在内圈放（1外2内），两滩泥紧挨在AC轴线上，等下2传毒完刚好一路由内向外连踩！",
            visuals: (role, _, _) =>
            {
                var list = new List<TeachingVisual>(6);
                AddUnactivatedPuddleVisuals(list, g2);
                var lp1 = UmadP1GravenImage2State.IsLightParty1(role);
                list.Add(new TeachingVisual.Circle(new Vector3(0f, 0f, -12.3f), 1.8f, lp1 ? FillSafe : FillCyan, lp1 ? BorderSafe : BorderCyan, "MT组北内放泥", Pulse: lp1));
                list.Add(new TeachingVisual.Circle(new Vector3(0f, 0f, 12.3f), 1.8f, !lp1 ? FillSafe : FillCyan, !lp1 ? BorderSafe : BorderCyan, "ST组南内放泥", Pulse: !lp1));
                return list;
            });

        // Gi2: Round 2 Rock Spread
        ExplainP1(
            gi2 + 29.4f, 3.9f,
            "2神像 · 第2轮岩石弹分散",
            watchGuide: new TeachingWatchGuide(
                "南北已有4滩未激活黑泥！核对自己是不是本轮岩石弹连线",
                "岩石组去四角单炸(6m绝不蹭人/4滩黑泥) ｜ 重力组缩回BOSS南北脚下",
                WatchAnchorKind.ArenaEdge, AnchorTag: "避开4滩黑泥 · 岩石去四角"),
            watchFor: "内圈黑泥刚落地！现在南北各有内外两滩未激活黑泥，第2轮【岩石弹】即将爆炸！",
            rule: "岩石组立刻去四角分散（绝不能炸队友和任何一滩黑泥），重力组缩回BOSS南北脚下！",
            instruction: role => !g2.IsR2Gravity(role)
                ? $"推导：{Seat(role)}是第2轮【岩石弹】→ 立刻跑去高亮四角分散位，避开队友和内外两圈黑泥！"
                : $"推导：{Seat(role)}是第2轮重力组→ 立刻缩回BOSS南北脚下，别碰任何黑泥！",
            destinationLabel: role => !g2.IsR2Gravity(role) ? $"{Seat(role)} 岩石四角位" : "重力组靠BOSS",
            actionBadge: role => !g2.IsR2Gravity(role) ? "[岩] 2轮岩石弹去四角！绿圈不蹭人/泥才安全" : "重力组缩回BOSS脚下 · 避开4滩黑泥",
            principle: "此时场上共有4滩未激活黑泥，6m岩石弹只要蹭到任意队友或任意黑泥都会直接团灭。",
            visuals: (role, playerPos, w) =>
            {
                var list = new List<TeachingVisual>(8);
                AddUnactivatedPuddleVisuals(list, g2);
                if (!g2.IsR2Gravity(role))
                    AddLiveRockRadiusCheck(list, role, playerPos, w, g2);
                return list;
            });

        // Gi2: Cleave 2
        ExplainP1(
            gi2 + 33.3f, 4.6f,
            "2神像 · 神像半场刀 2",
            watchGuide: new TeachingWatchGuide(
                "再次抬头看场北高空神像左右哪边亮大光球！",
                "左紫球劈西 → 去东躲 ｜ 右黄球劈东 → 去西躲；躲完立刻准备南北2传毒",
                WatchAnchorKind.WorldPoint, WorldAnchor: P1CleaveStatueMidAnchor, AnchorTag: "抬头看场北神像第2次光球"),
            watchFor: "再看场北神像第2次亮球：【左紫打西 → 去东躲；右黄打东 → 去西躲】！",
            rule: $"本把亮【{(g2.Cleave2EastUnsafe ? "右黄球 → 打东半场" : "左紫球 → 打西半场")}】→ 躲去【{(g2.Cleave2EastUnsafe ? "西(左)半场" : "东(右)半场")}】，躲完立刻准备南北2传毒！",
            instruction: role => $"推导：看到{(g2.Cleave2EastUnsafe ? "右黄球(打东)" : "左紫球(打西)")} → {Seat(role)}躲进【{(g2.Cleave2EastUnsafe ? "西(左)半场" : "东(右)半场")}】，同时记住下一步2传毒改为【TH北 / DPS南】！",
            destinationLabel: _ => g2.Cleave2EastUnsafe ? "躲西(左)半场" : "躲东(右)半场",
            actionBadge: _ => g2.Cleave2EastUnsafe ? "[黄] 右黄球劈东半场 → 立刻躲西(左)半场！" : "[紫] 左紫球劈西半场 → 立刻躲东(右)半场！",
            callouts: _ => [],
            principle: "第2次光球半场刀规则与第1次完全相同，躲完后马上进入【第2次传毒 + 4人踩黑泥】关键解谜环节。",
            visuals: (_, _, _) =>
            {
                var list = new List<TeachingVisual>(8);
                var dangerHeading = g2.Cleave2EastUnsafe ? MathF.PI / 2f : -MathF.PI / 2f;
                list.Add(new TeachingVisual.Cone(Vector3.Zero, dangerHeading, MathF.PI / 2f, 20.5f, FillDanger, BorderDanger, g2.Cleave2EastUnsafe ? "东半场危险!" : "西半场危险!"));
                list.Add(new TeachingVisual.Cone(Vector3.Zero, -dangerHeading, MathF.PI / 2f, 20.5f, 0x126AE68Cu, 0x6674EA96u, g2.Cleave2EastUnsafe ? "✓ 安全西半场" : "✓ 安全东半场"));
                AddUnactivatedPuddleVisuals(list, g2);
                return list;
            });

        // Gi2: Trap 2
        ExplainP1(
            gi2 + 37.9f, 3.8f,
            "2神像 · 连环环陷阱（第2次传毒）",
            watchGuide: new TeachingWatchGuide(
                "看状态栏 2毒 在谁身上（注意2传毒改南北分组！）",
                "TH北(A) / DPS南(C)：毒站外侧不动，无毒3队友贴毒内侧分摊被弹去对面凑4人",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏 2毒(TH北/DPS南)"),
            watchFor: "看状态栏！手握1神像接下红毒的 1TH + 1DPS 倒计时即将归零，第2次传毒结算！",
            rule: "鸟野2传毒改为南北分组：【TH全部去北(A侧)、DPS全部去南(C侧)】，毒站外、无毒3队友站内，击退一弹正好凑成南北各4人踩黑泥！",
            instruction: role =>
            {
                var isDps = IsDps(role);
                var holder = role == (isDps ? g2.Trap2Dps : g2.Trap2Support);
                return holder
                    ? $"推导：{Seat(role)}是【2毒持有者】→ 站在{(isDps ? "南(C)" : "北(A)")}侧靠外不动！等队友被弹走后，留在原地等对面飞来3人一起4人踩泥！"
                    : $"推导：{Seat(role)}无毒→ 贴在{(isDps ? "南(C)" : "北(A)")}侧2毒【内侧】4人分摊，被击退弹飞到{(isDps ? "北(A)" : "南(C)")}侧和对面原毒一起踩泥！";
            },
            destinationLabel: role => role == (IsDps(role) ? g2.Trap2Dps : g2.Trap2Support) ? "2毒站外侧" : "无毒站内侧吃击退",
            actionBadge: role => role == (IsDps(role) ? g2.Trap2Dps : g2.Trap2Support)
                ? $"[2毒] 你是2毒 · 站{(IsDps(role) ? "南(C)" : "北(A)")}外侧不动"
                : $"[击退] 无毒贴内侧 · 吃击退飞去{(IsDps(role) ? "北(A)" : "南(C)")}踩泥",
            alternateNote: role => role == (IsDps(role) ? g2.Trap2Dps : g2.Trap2Support)
                ? "换点名：若你无毒，贴本侧毒内侧吃击退飞向对面半场，落地立刻与对面原毒合踩南北黑泥。"
                : "换点名：若你是2毒，站本侧靠外(±6.5m)原地不动，等对面3人飞过来再一起先踩内泥后踩外泥。",
            principle: "2传毒同样是4人分摊+击退；鸟野故意按南北(TH北/DPS南)站位，击退一弹正好把对面3人送到原毒身边，凑齐南北各4人去分摊引爆激活的黑泥！",
            visuals: (role, _, w) =>
            {
                var list = new List<TeachingVisual>(8);
                AddUnactivatedPuddleVisuals(list, g2);
                var isDps = IsDps(role);
                var myHolderRole = isDps ? g2.Trap2Dps : g2.Trap2Support;
                var holderPos = w.Party.Get(myHolderRole)?.Position ?? new Vector3(0f, 0f, isDps ? 6.5f : -6.5f);
                list.Add(new TeachingVisual.Circle(holderPos, 1.4f, FillAmber, BorderAmber, $"[毒] 2毒({Seat(myHolderRole)})", Pulse: true, IsAnswer: false));
                if (role != myHolderRole)
                {
                    list.Add(new TeachingVisual.KnockbackPreview(
                        holderPos,
                        14.0f,
                        FixedFromOrigin: false,
                        ClampRadius: 25f,
                        landing =>
                        {
                            var onArena = landing.Length() < 18.8f;
                            var rightHalf = isDps ? landing.Y < -1.0f : landing.Y > 1.0f;
                            if (onArena && rightHalf) return (true, isDps ? "✓ 安全弹去北侧踩泥" : "✓ 安全弹去南侧踩泥");
                            if (!onArena) return (false, "× 会被弹下场！站到毒靠中场内侧");
                            return (false, "× 站错侧了！站到毒内侧");
                        }));
                }
                return list;
            });

        // Gi2: Clear Puddles (Inner then Outer)
        ExplainP1(
            gi2 + 41.7f, 8.6f,
            "2神像 · 4人踩爆全部黑泥（先内后外）",
            watchGuide: new TeachingWatchGuide(
                "看南北4滩黑泥发光激活（原毒等对面3队友落地凑齐4人再踩！）",
                "口诀【先内后外】：南北各4人齐步先进内圈黑泥，炸完再一起进外圈黑泥",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看南北激活黑泥(先内后外)"),
            watchFor: "2传毒落地瞬间，南北4滩黑泥变暗发光激活！每滩黑泥踩进去会延迟引爆4人分摊AOE。",
            rule: "口诀【先内后外】：原毒 + 对面飞来3人 = 4人同进同出，先一起踩内圈黑泥，炸完再一起踩外圈黑泥！单人抢先踩会直接被炸死！",
            instruction: role =>
            {
                var isDps = IsDps(role);
                var goesNorth = (isDps && role != g2.Trap2Dps) || role == g2.Trap2Support;
                var waitTip = (role == g2.Trap2Support || role == g2.Trap2Dps) ? "（你是原毒，先稍等半秒等对面3队友落齐再一起踩！）" : "";
                return $"推导：{Seat(role)}现在在【{(goesNorth ? "北侧(A)" : "南侧(C)")}】→ 4人齐步【①先踩内圈黑泥 → 炸完②再踩外圈黑泥】！{waitTip}";
            },
            destinationLabel: _ => "4人踩泥(先内后外)",
            actionBadge: role =>
            {
                var isDps = IsDps(role);
                var goesNorth = (isDps && role != g2.Trap2Dps) || role == g2.Trap2Support;
                return $"[踩泥] {(goesNorth ? "北侧" : "南侧")} 4人合踩黑泥：①先内泥 → ②再外泥";
            },
            callouts: _ => [],
            principle: "激活后的黑泥踩入后会延迟引爆高伤4人分摊【重重力】，少人踩会暴毙，漏踩任何一滩都会导致2神像解谜失败（无法进真P3）！",
            visuals: (role, playerPos, _) =>
            {
                var isDps = IsDps(role);
                var goesNorth = (isDps && role != g2.Trap2Dps) || role == g2.Trap2Support;
                var inner2 = g2.GetHalfAverageDrop(g2.R2GravityDrops, goesNorth, new Vector2(0f, goesNorth ? -12.3f : 12.3f));
                var outer2 = g2.GetHalfAverageDrop(g2.R1GravityDrops, goesNorth, new Vector2(0f, goesNorth ? -18.4f : 18.4f));
                var inner = new Vector3(inner2.X, 0f, inner2.Y);
                var outer = new Vector3(outer2.X, 0f, outer2.Y);
                return
                [
                    new TeachingVisual.Circle(inner, 3.2f, FillSafe, BorderSafe, "① 先踩内圈泥", Pulse: true),
                    new TeachingVisual.Circle(outer, 3.2f, FillAmber, BorderAmber, "② 炸完踩外圈泥"),
                    new TeachingVisual.LinkLine(playerPos, inner, ColorGreen, "① 内泥", Dashed: true),
                    new TeachingVisual.LinkLine(inner, outer, ColorGold, "② 外泥", Dashed: true),
                ];
            });

        // Gi2: Raidwide + Overdrive 2
        ExplainP1(
            gi2 + 50.3f, 17.7f,
            "2神像收尾 · 制裁之光 & 超驱动×3",
            watchGuide: new TeachingWatchGuide(
                "看全屏「制裁之光」与北侧主T三连「超驱动」",
                "回中吃AOE，非T留南侧远离主T；立刻准备看3神像状态栏两个方向箭头",
                WatchAnchorKind.Boss, AnchorTag: "看制裁之光与北侧主T"),
            watchFor: "先全屏AOE【制裁之光】，随后BOSS对一仇瞬发三连【超驱动】死刑，紧接着进入 3神像！",
            rule: "全员回中吃群减群抬，AOE后主吃T北侧开无敌单吃超驱动，其余人留南侧准备看【唰拉拉传送】方向箭头。",
            instruction: role => role == state.Overdrive2Tank
                ? $"你是超驱动主吃T({Seat(role)})：吃完【制裁之光】回北侧开无敌单吃三连【超驱动】！"
                : $"{Seat(role)}：回中集合吃【制裁之光】奶与减伤，避开北侧吃超驱动的T，准备3神像排16个箭头！",
            actionBadge: role => role == state.Overdrive2Tank ? "[死刑] 制裁之光 → 北侧开无敌吃三连超驱动" : "回中吃制裁之光 → 准备3神像16箭头",
            principle: "2神像压轴AOE+三连死刑，稳住团血即可无减员进入P1最后一个大机制【3神像·唰拉拉传送】。");

        // Gi3: Arrow Drop 1 (7s)
        ExplainP1(
            gi3 + 1.5f, 13.1f,
            "3神像 · 唰拉拉传送（放第1个 7秒箭头）",
            watchGuide: new TeachingWatchGuide(
                "看自己状态栏 2 个方向箭头（7秒先落 / 10秒后落），判断同向还是异向！",
                "方逆正方形(±12m)：北←左、西↓下、南→右、东↑上；同向同边并排，异向拼角(间距>4m)",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏 7s/10s 方向箭头"),
            watchFor: "看状态栏新出现的2个方向箭头（7秒先落、10秒后落）！4人两箭头方向相同=同向组，4人方向不同=异向组。",
            rule: "鸟野【方逆】排法：16个箭头沿距场中12m的正方形四边逆时针接力（北边全←左、西边全↓下、南边全→右、东边全↑上），严禁两箭头相距小于4m相撞！",
            instruction: role =>
            {
                var (at7, at10) = g3.ExpiryDirections(role);
                var kind = at7 == at10 ? $"同向组（双{ArrowDirCn(at7)}）" : $"异向组（7s先落{ArrowDirCn(at7)} → 10s后落{ArrowDirCn(at10)}）";
                var sideDesc = ArrowEdgeCn(at7);
                return $"推导：{Seat(role)}抽到【{kind}】→ 第1个【{ArrowDirCn(at7)}】放在【{sideDesc}】。{(at7 == at10 ? "先正点，后逆着箭头走约6米。" : "按两个箭头的转角定位。")}";
            },
            destinationLabel: role => $"放第1箭头({ArrowDirCn(g3.ExpiryDirections(role).At7s)})",
            actionBadge: role =>
            {
                var (at7, at10) = g3.ExpiryDirections(role);
                return $"→ 放①号 7s箭头【{ArrowDirCn(at7)}】（下个②号：{ArrowDirCn(at10)}）";
            },
            alternateNote: role => g3.ExpiryDirections(role).At7s == g3.ExpiryDirections(role).At10s
                ? "换点名：若抽到【异向组】，两个箭头方向相邻，需依次放在正方形角落与相邻边上，帮四条边首尾相连。"
                : "换点名：若抽到【同向组】，两个箭头方向相同，并排放在同一条正方形边上（先正点、再逆着箭头移动约 6 米）即可。",
            principle: "每个箭头落地后会变成地面传送阵（踩上向箭头方向推6m）。全场16个箭头必须首尾相连排成逆时针闭环且绝不相撞，混乱阶段才能被4名混乱队友连环踩光！",
            visuals: (role, _, _) =>
            {
                var list = new List<TeachingVisual>(8);
                AddGi3CcwSquareGuide(list);
                var (at7, at10) = g3.ExpiryDirections(role);
                var p1 = Gi3ArrowDropPoint(g3, role, firstDrop: true);
                var p2 = Gi3ArrowDropPoint(g3, role, firstDrop: false);
                var v1 = new Vector3(p1.X, 0f, p1.Y);
                var v2 = new Vector3(p2.X, 0f, p2.Y);
                list.Add(new TeachingVisual.Arrow(v1, ArrowHeadingRad(at7), 4.8f, ColorGreen, $"① 7s放这({ArrowDirCn(at7)})"));
                list.Add(new TeachingVisual.Circle(v2, 1.15f, FillAmber, BorderAmber, $"② 10s再放这({ArrowDirCn(at10)})"));
                list.Add(new TeachingVisual.Arrow(v2, ArrowHeadingRad(at10), 3.6f, ColorGold));
                list.Add(new TeachingVisual.LinkLine(v1, v2, ColorGold, "稍后移到②", Dashed: true));
                return list;
            });

        // Gi3: Arrow Drop 2 (10s)
        ExplainP1(
            gi3 + 14.6f, 3.6f,
            "3神像 · 放第2个 10秒箭头",
            watchGuide: new TeachingWatchGuide(
                "看状态栏 10s 箭头剩余时间与地面已落箭头（非混乱绝不能误踩！）",
                "把第2个箭头补进对应逆时针正方形边(与旧箭头间距>4m)，一落立刻绕开撤出",
                WatchAnchorKind.SelfStatus, AnchorTag: "看 10s 箭头与地面旧箭头"),
            watchFor: "第1个箭头刚落地（3秒保护期内离开即可，绝不能让第2个箭头与任何已有箭头距离小于4m！）。",
            rule: "同向从正点逆着箭头走约6米，异向按转角补齐逆时针方阵，落地一瞬间立刻绕开地面箭头去3传毒！",
            instruction: role =>
            {
                var (_, at10) = g3.ExpiryDirections(role);
                return $"推导：第2个【{ArrowDirCn(at10)}】箭头属于【{ArrowEdgeCn(at10)}】→ 同向逆箭头方向移动约6米，异向补角，落下后避开箭头去3传毒。";
            },
            destinationLabel: role => $"放第2箭头({ArrowDirCn(g3.ExpiryDirections(role).At10s)})",
            actionBadge: role => $"→ 立刻放②号 10s箭头【{ArrowDirCn(g3.ExpiryDirections(role).At10s)}】· 放完绕开箭头！",
            principle: "补齐全部16个箭头形成每边4个、首尾相接的逆时针大正方形；放完后在混乱生效前，任何人误踩箭头都会立刻判解谜失败！",
            visuals: (role, _, w) =>
            {
                var list = new List<TeachingVisual>(16);
                AddGi3CcwSquareGuide(list);
                AddLiveGroundArrowsWarning(list, activeArrows, warnDontTouch: true);
                var (_, at10) = g3.ExpiryDirections(role);
                var p2 = Gi3ArrowDropPoint(g3, role, firstDrop: false);
                var v2 = new Vector3(p2.X, 0f, p2.Y);
                list.Add(new TeachingVisual.Arrow(v2, ArrowHeadingRad(at10), 4.8f, ColorGreen, $"② 10s放这({ArrowDirCn(at10)})"));
                return list;
            });

        // Gi3: Trap 3
        ExplainP1(
            gi3 + 18.2f, 4.9f,
            "3神像 · 连环环陷阱（第3次传毒）",
            watchGuide: new TeachingWatchGuide(
                "看状态栏 3毒 + 高处女神(混乱)/低处凯夫卡(睡眠)连线，脚下绕开16箭头",
                "TH西北1点 / DPS东南3点：毒站外、无毒3队友贴内4人分摊，传完直奔全固定正点位",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏 3毒 + 混乱/睡眠线"),
            watchFor: "最后一次红毒倒计时即将归零！同时高处女神(混乱)/低处凯夫卡(睡眠)连线出现，脚下绕开刚放的16个箭头！",
            rule: "鸟野3传毒固定【TH去西北1点、DPS去东南3点】：毒靠外、无毒3队友靠内，4人分摊传完毒即彻底消失！",
            instruction: role =>
            {
                var isDps = IsDps(role);
                var holder = role == (isDps ? g3.ConfettiStackDps : g3.ConfettiStackSupport);
                var willConfuse = isDps == g3.DpsGetsConfused;
                return $"推导：{Seat(role)}去【{(isDps ? "东南3点" : "西北1点")}】传毒（{(holder ? "你是3毒站外侧不动" : "无毒站内侧吃分摊")}）！同时看连线：你稍后是【{(willConfuse ? "高处女神→混乱(自动踩箭头)" : "低处凯夫卡→睡眠(站定不动)")}】。";
            },
            destinationLabel: role => IsDps(role) ? "DPS东南3传毒" : "TH西北1传毒",
            actionBadge: role =>
            {
                var isDps = IsDps(role);
                var holder = role == (isDps ? g3.ConfettiStackDps : g3.ConfettiStackSupport);
                return holder
                    ? $"[3毒] 你是3毒 · {(isDps ? "东南3点" : "西北1点")}外侧不动"
                    : $"[击退] 3传毒 · 贴{(isDps ? "东南3点" : "西北1点")}内侧吃击退";
            },
            principle: "这是进真P3的第3次（最后一次）传毒！传完后毒BUFF消失，紧接着跑向全固定正点夹心位触发混乱踩16箭头。",
            visuals: (role, _, w) =>
            {
                var list = new List<TeachingVisual>(20);
                AddLiveGroundArrowsWarning(list, activeArrows, warnDontTouch: true);
                var isDps = IsDps(role);
                var myHolderRole = isDps ? g3.ConfettiStackDps : g3.ConfettiStackSupport;
                var holderPos = w.Party.Get(myHolderRole)?.Position ?? new Vector3(isDps ? 6f : -6f, 0f, isDps ? 6f : -6f);
                list.Add(new TeachingVisual.Circle(holderPos, 1.4f, FillAmber, BorderAmber, $"[毒] 3毒({Seat(myHolderRole)})", Pulse: true, IsAnswer: false));
                if (role != myHolderRole)
                {
                    list.Add(new TeachingVisual.KnockbackPreview(
                        holderPos,
                        14.0f,
                        FixedFromOrigin: false,
                        ClampRadius: 25f,
                        landing => landing.Length() < 18.8f
                            ? (true, "✓ 3传毒安全击退")
                            : (false, "× 会被弹下场！站到毒内侧")));
                }
                return list;
            });

        // Gi3: Cardinal Fixed Confused/Sleep + Watch Gaze Statue
        var gazeTarget = g3.GazeInverted ? new Vector3(-5f, 0f, -75f) : new Vector3(5.25f, 0f, -66f);
        ExplainP1(
            gi3 + 23.1f, 12.1f,
            "3神像 · 全固定混乱/睡眠（踩16箭头）",
            watchGuide: new TeachingWatchGuide(
                "跑向固定正点位(绕开箭头)，同时抬头瞄场北两尊神像哪边亮眼！",
                "固定夹心 A=MT/D3 B=ST/D4 C=D2/H2 D=D1/H1；记住：东北紫眼=背对 ｜ 西北黄眼=面对",
                WatchAnchorKind.WorldPoint, WorldAnchor: P1GazeStatueMidAnchor, AnchorTag: "抬头瞄场北神像眼睛(紫/黄)"),
            watchFor: "①跑向自己全固定正点位（绕开箭头别提前踩！）；②混乱踩箭的同时抬眼瞄场北神像眼睛：【东北亮紫眼=背对、西北亮黄问号眼=面对】！",
            rule: "鸟野【全固定】夹心站位：A=MT内/D3外，B=ST内/D4外，C=D2内/H2外，D=D1内/H1外。每正点必是1TH+1DPS（1混乱1睡眠）把正点箭头夹在中间！",
            instruction: role =>
            {
                var spotDesc = role switch
                {
                    PartyRole.MainTank => "A点内侧(正北8m)",
                    PartyRole.PhysRangedDps => "A点外侧(正北15.5m)",
                    PartyRole.OffTank => "B点内侧(正东8m)",
                    PartyRole.CasterDps => "B点外侧(正东15.5m)",
                    PartyRole.MeleeDpsB => "C点内侧(正南8m)",
                    PartyRole.ShieldHealer => "C点外侧(正南15.5m)",
                    PartyRole.MeleeDpsA => "D点内侧(正西8m)",
                    _ => "D点外侧(正西15.5m)",
                };
                var isConfused = IsDps(role) == g3.DpsGetsConfused;
                var gazePreview = g3.GazeInverted ? "西北神像亮【黄问号眼】→ 稍后要【面对西北】" : "东北神像亮【紫眼】→ 稍后要【背对东北】";
                return $"推导：{Seat(role)}永远固定去【{spotDesc}】！本把你是【{(isConfused ? "混乱组：与睡眠队友对准正点，等自动传送。落点偏离下一枚可能断传！" : "睡眠组：站定别提前碰箭头，充当混乱队友的直线靶标！")}】顺眼记住：{gazePreview}！";
            },
            destinationLabel: role => $"{Seat(role)} 全固定夹心位",
            actionBadge: role =>
            {
                var isConfused = IsDps(role) == g3.DpsGetsConfused;
                var eye = g3.GazeInverted ? "下步黄眼=面对" : "下步紫眼=背对";
                return $"{(isConfused ? "[混乱] 混乱组 · 站正点夹箭" : "[睡眠] 睡眠组 · 站正点别碰箭")} · {eye}";
            },
            alternateNote: role => (IsDps(role) == g3.DpsGetsConfused)
                ? "换点名：若你连到低处凯夫卡【睡眠】，站位完全不变！站定在正点另一侧充当混乱队友的靶标，别提前碰箭头即可。"
                : "换点名：若你连到高处女神【混乱】，站位完全不变！混乱生效后会自动直线走向对面睡眠队友，检查连续传送是否中断。",
            principle: "鸟野固定夹心要求两人和正点箭头对齐。每跳6m，落点偏离下一枚箭头会断传。混乱结束须清满16枚。实战若连续断传，可与队伍约定魅惑外、睡眠内，本练习仍按职能固定。",
            visuals: (role, _, w) =>
            {
                var list = new List<TeachingVisual>(22);
                AddLiveGroundArrowsWarning(list, activeArrows, warnDontTouch: w.Party.Get(role)?.ActorControl.Confused != true);
                list.Add(new TeachingVisual.LinkLine(new Vector3(0f, 0f, -8f), new Vector3(0f, 0f, -15.5f), ColorCyan, "A:MT/D3", Dashed: true));
                list.Add(new TeachingVisual.LinkLine(new Vector3(8f, 0f, 0f), new Vector3(15.5f, 0f, 0f), ColorCyan, "B:ST/D4", Dashed: true));
                list.Add(new TeachingVisual.LinkLine(new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, 15.5f), ColorCyan, "C:D2/H2", Dashed: true));
                list.Add(new TeachingVisual.LinkLine(new Vector3(-8f, 0f, 0f), new Vector3(-15.5f, 0f, 0f), ColorCyan, "D:D1/H1", Dashed: true));
                return list;
            });

        // Gi3: Final Gaze + Fire/Thunder
        var gazeText = g3.GazeInverted ? "西北黄问号眼（反转视线→必须面对西北神像！）" : "东北紫眼（普通视线→必须背对东北神像！）";
        var g3FireText = g3.FireIsLie
            ? $"红问号=假（头顶显示{(g3.FireShowsStackIcon ? "分摊" : "分散")}，实际反转成【{(g3.FireIsStack ? "4人分摊" : "8人分散")}】！）"
            : $"蓝球=真（按提示执行【{(g3.FireIsStack ? "4人分摊" : "8人分散")}】）";
        var g3ThunderText = g3.ThunderIsLie ? "红问号=假（踩进斜直线提示！）" : "蓝球=真（躲开斜直线提示）";
        var g3BossTruthTag =
            $"火:{(g3.FireIsLie ? "红?=假→" : "蓝=真→")}{(g3.FireIsStack ? "分摊" : "分散")} ｜ 雷:{(g3.ThunderIsLie ? "红?=假(踩线!)" : "蓝=真(躲线)")}";

        ExplainP1(
            gi3 + 35.2f, 7.5f,
            "3神像 · 神像威光 + 终极火雷",
            watchGuide: new TeachingWatchGuide(
                "核对场北神像眼(东北紫/西北黄) + 凯夫卡头顶【火雷】蓝真/红假",
                "先站雷安全区(分摊TH西北/DPS东南，或8人分散)，再按【东北紫背对 / 西北黄面对】转身",
                WatchAnchorKind.WorldPoint, WorldAnchor: P1GazeStatueMidAnchor, AnchorTag: "核对神像眼面向 + 火雷"),
            watchFor: $"同时核对两件事：①神像眼={gazeText}；②BOSS头顶【火雷】：火={g3FireText}，雷={g3ThunderText}！",
            rule: "雷安全区内分摊 TN 1、DPS 3。分散 MT 1、ST 4、D1 2、D2 3、H1 A、H2 D、D3 C、D4 B。最后紫背黄看。",
            instruction: role => $"推导：①雷={(g3.ThunderIsLie ? "踩线提示" : "躲线提示")} + 火最终为【{(g3.FireIsStack ? (IsDps(role) ? "DPS东南4人分摊" : "TH西北4人分摊") : "8人各自固定分散")}】→ {Seat(role)}先站进对应安全区；②神像眼是{(g3.GazeInverted ? "黄问号眼→读条结算前务必【面对西北神像】！" : "紫眼→读条结算前务必【背对东北神像】！")}",
            destinationLabel: role => g3.FireIsStack ? (IsDps(role) ? "DPS4人分摊" : "TH4人分摊") : $"{Seat(role)} 最终分散位",
            facing: _ => new TeachingFacing(gazeTarget, Away: !g3.GazeInverted, g3.GazeInverted ? "面对西北神像" : "背对东北神像"),
            actionBadge: _ =>
                $"{(g3.GazeInverted ? "[眼] 黄眼面对西北" : "[眼] 紫眼背对东北")} · {(g3.FireIsStack ? "4人分摊" : "8人分散")} · {(g3.ThunderIsLie ? "[假]雷踩线" : "[真]雷躲线")}",
            callouts: _ =>
            [
                new TeachingCallout(Vector3.Zero, g3BossTruthTag, g3.FireIsLie || g3.ThunderIsLie ? ColorCoral : ColorCyan, 3.8f, IsAnswer: true),
                new TeachingCallout(new Vector3(gazeTarget.X * 0.25f, 0f, -18.5f), g3.GazeInverted ? "[眼] 西北黄眼：面对这里!" : "[眼] 东北紫眼：背对这里!", ColorViolet, 2.2f, IsAnswer: true),
            ],
            alternateNote: _ => g3.GazeInverted
                ? "换点名：若东北神像亮【紫眼】，则改为【背对】东北神像；火若真假反转，4人分摊与8人分散互换。"
                : "换点名：若西北神像亮【黄问号眼】，则改为【面对】西北神像；火若真假反转，4人分摊与8人分散互换。",
            principle: "混乱刚解除就同时判定三件事：斜向双雷线 + 神像视线（紫眼看就会石化、黄问号眼不看就会石化！）+ 真/假火分摊分散。先落位再转身最稳！",
            visuals: (role, playerPos, w) =>
            {
                var list = new List<TeachingVisual>(6);
                AddThunderVisuals(list, g3.ThunderRealOffset, g3.ThunderOrientation, g3.ThunderIsLie);
                if (!g3.FireIsStack)
                    AddLiveSpreadRadiusCheck(list, role, playerPos, w, 5.0f, "火分散");
                return list;
            });

        // P1 Burn
        ExplainP1(
            gi3 + 42.7f, 15.0f,
            "P1 收尾 · 压血进 P2",
            watchGuide: new TeachingWatchGuide(
                "看凯夫卡剩余血量条（3神像机制已全部结束）",
                "全力集火将凯夫卡压至 15% 以下转场进入 P2（神凯夫卡）",
                WatchAnchorKind.Boss, AnchorTag: "看凯夫卡剩余血量"),
            watchFor: "3神像全部机制已结束，即将检测 BOSS 血量是否低于 15%。",
            rule: "全力输出将凯夫卡血量压至 15% 以下，即可顺利转场进入 P2（神凯夫卡）！",
            instruction: role => $"{Seat(role)}：全力集火输出，把凯夫卡血量压至 15% 以下转场进 P2！",
            actionBadge: _ => "[转场] 全力输出！血量压至 15% 以下进 P2",
            principle: "P1狂暴前只需压低至15%血量即可过关；若前面3次传毒+4黑泥+16箭头全成，转场会进入真P2（可进P3）。");
    }

    private static string ArrowDirCn(TelePortentDirection dir) => dir switch
    {
        TelePortentDirection.Up => "↑上(北)",
        TelePortentDirection.Down => "↓下(南)",
        TelePortentDirection.Left => "←左(西)",
        TelePortentDirection.Right => "→右(东)",
        _ => "?",
    };

    private static string ArrowEdgeCn(TelePortentDirection dir) => dir switch
    {
        TelePortentDirection.Left => "北边(Z=-12，逆时针往左推)",
        TelePortentDirection.Down => "西边(X=-12，逆时针往下推)",
        TelePortentDirection.Right => "南边(Z=+12，逆时针往右推)",
        TelePortentDirection.Up => "东边(X=+12，逆时针往上推)",
        _ => "正方形边",
    };

    // ===================== PHASE 2 LIVE LESSONS =====================

    internal static string TowerRefreshRule(int round) => round switch
    {
        7 => "B组踩完第4次，标记清空。A组保留双扇双钢，准备最后一轮。",
        8 => "A组踩完第4次，全队标记清空。",
        2 or 4 or 6 => "仅踩塔者换标，闲人保留原标记。正常结算后全队合计3扇、3钢、2摊。",
        _ => "仅踩塔者换标，闲人保留原标记。正常结算后全队合计4扇、4钢，无分摊。",
    };

    internal static void AttachP2(UmadP2FullState state, SimWorld world, float timeShift = 0f, float endFightTime = float.MaxValue)
    {
        var t = world.Teaching;
        t.SetOverview(OverviewForStage(2));

        const float tf = UmadP2FullScenario.ForsakenOffset;
        var fs = state.Forsaken;

        void ExplainP2(
            float fromFightTime,
            float duration,
            string title,
            string watchFor,
            string rule,
            Func<PartyRole, string> instruction,
            Func<PartyRole, Vector3?>? destination = null,
            Func<PartyRole, string?>? destinationLabel = null,
            Func<PartyRole, TeachingFacing?>? facing = null,
            Func<PartyRole, string?>? actionBadge = null,
            Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
            float quizRevealSeconds = 2.4f,
            Func<PartyRole, string?>? alternateNote = null,
            string principle = "",
            Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
            TeachingWatchGuide? watchGuide = null)
            => ExplainShifted(t, timeShift, endFightTime, fromFightTime, duration, title, watchFor, rule, instruction,
                destination, destinationLabel, facing, actionBadge, callouts, quizRevealSeconds, alternateNote,
                principle, visuals, watchGuide: watchGuide);

        var initialStacks = fs.Lockons
            .Where(kv => kv.Value == LockonId.ForsakenStack)
            .Select(kv => kv.Key)
            .ToList();
        var alphaSet = new HashSet<PartyRole>();
        if (initialStacks.Count >= 2)
        {
            alphaSet.Add(initialStacks[0]);
            alphaSet.Add(initialStacks[1]);
            alphaSet.Add((PartyRole)(((int)initialStacks[0] + 2) % 4));
            alphaSet.Add((PartyRole)((((int)initialStacks[1] - 2) % 4) + 4));
        }

        // Opener + Ultimate Embrace
        ExplainP2(
            0.5f, 16.5f,
            "P2 开场 · 终末双腕（双T物理死刑）",
            watchGuide: new TeachingWatchGuide(
                "看「终末双腕」一仇目标与单吃或分摊安排",
                "看本轮单吃或分摊安排，主吃T在北，其余人避开正面",
                WatchAnchorKind.Boss, AnchorTag: "看BOSS读条与正面"),
            watchFor: "BOSS读条【终末双腕】（每次读条只对当前一仇发动一次物理死刑）。",
            rule: $"{EmbracePlan(state.FirstUltimateEmbrace)}，其余6人站BOSS南侧身后输出，准备进【遗弃末世】8轮双人塔。",
            instruction: role => IsTank(role)
                ? $"{Seat(role)}：{EmbracePlan(state.FirstUltimateEmbrace)}，保持正面远离人群！"
                : $"{Seat(role)}：稳站BOSS南侧背后输出，奶妈看紧双T血量，即将读条【遗弃末世】开启8轮双人塔！",
            principle: "【终末双腕】是高伤120°扇形物理死刑，非T站在正面会被直接劈死；死刑后紧接转场AOE【遗弃末世】进入P2核心运动会。");

        // Forsaken intro
        ExplainP2(
            tf + 0.5f, 10.5f,
            "遗弃末世 · 识别 AB 组（2222 1238）",
            watchGuide: new TeachingWatchGuide(
                "只看【自己和固定搭档】头顶亮出的图标（MT+H1 / ST+H2 / D1+D3 / D2+D4）",
                "同组含「分摊」= A组(踩1/2/3/8轮) ｜ 双扇或双钢 = B组(踩4/5/6/7轮)",
                WatchAnchorKind.SelfStatus, AnchorTag: "看自己与搭档头顶图标"),
            watchFor: "全员刚获得4层【咏唱危机】与头顶图标（分摊/扇形/钢铁）！立刻只看【自己和固定搭档】的图标！",
            rule: "固定搭档【MT+H1 / ST+H2 / D1+D3 / D2+D4】：同组含【分摊】= A组(踩1/2/3/8轮)；同组是【双扇或双钢】= B组(踩4/5/6/7轮)！",
            instruction: role =>
            {
                var isA = alphaSet.Contains(role);
                var mark = ForsakenMarkCn(fs.Lockons.GetValueOrDefault(role));
                return $"推导：{Seat(role)}头顶是【{mark}】，与固定搭档对比后属于【{(isA ? "A组(含分摊) → 踩第 1、2、3、8 轮，4~7轮在塔外做闲人" : "B组(双扇/双钢) → 1~3、8轮在塔外做闲人，4~7轮连踩4轮塔")}】！";
            },
            destinationLabel: role => alphaSet.Contains(role) ? "A组(踩1238)" : "B组(踩4567)",
            alternateNote: role => alphaSet.Contains(role)
                ? "换点名：若你和搭档是双扇或双钢，就变成 B组——前3轮和第8轮在塔外当闲人，4~7轮连踩4轮消光4层！"
                : "换点名：若你和搭档里有人带分摊，就变成 A组——先连踩1/2/3轮，4~7轮当闲人，第8轮再踩收尾塔！",
            principle: "每人必须踩满4轮双人塔清空4层【咏唱危机】（8轮后未清完团灭），且每座塔必须恰好2人！用固定搭档分出A/B组，刚好保证每轮4人踩塔、4人做闲人互不冲突。");

        // 8 Tower Rounds + 4 End Attacks
        float[] roundStarts = [11.0f, 23.4f, 38.7f, 44.5f, 59.8f, 65.5f, 80.8f, 86.6f];
        float[] roundEnds   = [23.4f, 33.4f, 44.5f, 54.5f, 65.5f, 75.5f, 86.6f, 96.6f];

        for (var r = 0; r < UmadP2ForsakenState.TowerRounds; r++)
        {
            var roundIdx = r;
            var isOdd = roundIdx % 2 == 0;
            var isAGroupRound = roundIdx is < 3 or 7;
            var handoff = roundIdx == 0
                ? "与扇形同属 TN 或同属 DPS 的分摊去左塔，另一人去右塔。"
                : "两名分摊看上轮结算：不同塔各留原边，同塔左扇或左钢去新左，右扇或右钢去新右。";
            var endIdx = isOdd ? -1 : roundIdx / 2;
            var endPlan = isOdd ? "" : EndPlan(endIdx, fs.EndAttacks[endIdx] == EndAttack.PastsEnd);

            ExplainP2(
                tf + roundStarts[roundIdx],
                roundEnds[roundIdx] - roundStarts[roundIdx],
                $"遗弃末世 · 第 {roundIdx + 1}/8 轮双人塔（{(isAGroupRound ? "A组踩塔" : "B组踩塔")}）",
                watchGuide: isOdd
                    ? new TeachingWatchGuide(
                        $"第{roundIdx + 1}轮(奇数)：以BOSS为12点看双塔方向 + 自己头顶图标（分摊/扇形/钢铁）",
                        $"{(isAGroupRound ? "A组" : "B组")}踩塔：左塔【摊+扇】、右塔【钢+摊】(每塔2人) ｜ 闲人T/H左塔外、近/远右塔外",
                        WatchAnchorKind.ArenaEdge, AnchorTag: $"看第{roundIdx + 1}轮双塔与图标")
                    : new TeachingWatchGuide(
                        $"第{roundIdx + 1}轮(偶数)：看双塔与自身图标 + 瞄一眼BOSS读条（过去终结 / 未来终结）！",
                        $"{(isAGroupRound ? "A组" : "B组")}踩塔：左塔【双扇】、右塔【双钢】 ｜ 闲人T/H左塔外引扇、近/远右塔外躲钢{(roundIdx == 7 ? "，结束先到A集合" : "")}",
                        WatchAnchorKind.ArenaEdge, AnchorTag: $"看第{roundIdx + 1}轮双塔 + BOSS读条"),
                watchFor: isOdd
                    ? "以BOSS为12点看亮起的2座塔：左塔【分摊+扇形】、右塔【钢铁+分摊】，每塔必须恰好2人！"
                    : $"以BOSS为12点看双塔：左塔【双扇形】、右塔【双钢铁】！同时瞄一眼BOSS读条：【{endPlan}】！",
                rule: isOdd
                    ? handoff + "闲人组站塔外——T/H去左塔外帮分摊并引走扇形，近/远去右塔外帮分摊并避开钢铁！"
                    : "双扇进左塔、双钢进右塔，同塔两人左右错开。面向 BOSS 记住结算时的左右。闲人 T/H 左塔外引扇，近/远右塔外躲钢。",
                instruction: role =>
                {
                    var active = alphaSet.Contains(role) == isAGroupRound;
                    var mark = ForsakenMarkCn(fs.Lockons.GetValueOrDefault(role));
                    var endHint = !isOdd
                        ? $" ｜ 记住下步【{endPlan}】"
                        : "";
                    if (active)
                    {
                        var task = isOdd && fs.Lockons.GetValueOrDefault(role) == LockonId.ForsakenStack
                            ? handoff : isOdd ? "扇形进左塔，钢铁进右塔。" : "双扇左塔，双钢右塔，记住结算时的左右。";
                        return $"第{roundIdx + 1}轮 {Seat(role)}【{mark}】{task}每塔恰好2人。{endHint}";
                    }
                    var idleTask = IsTank(role) || IsHealer(role)
                        ? "你是闲人T/H→留在左塔外高亮位帮引扇形/分摊，绝不进塔！"
                        : "你是闲人近/远→留在右塔外高亮位帮分摊/躲钢铁，绝不进塔！";
                    return $"推导：第{roundIdx + 1}轮由{(isAGroupRound ? "A组" : "B组")}踩塔，{Seat(role)}本轮做闲人→ {idleTask}{endHint}";
                },
                destinationLabel: role => alphaSet.Contains(role) == isAGroupRound
                    ? $"第{roundIdx + 1}轮踩塔({ForsakenMarkShort(fs.Lockons.GetValueOrDefault(role))})"
                    : $"第{roundIdx + 1}轮闲人位",
                callouts: _ =>
                {
                    var (d1, d2) = fs.GetTowers(roundIdx);
                    var p1 = d1.Apply(new Placement(new Vector3(0f, 0f, -8f), 0f)).Position;
                    var p2 = d2.Apply(new Placement(new Vector3(0f, 0f, -8f), 0f)).Position;
                    return
                    [
                        new TeachingCallout(p1, isOdd ? "右塔(钢+摊)" : "右塔(双钢)", ColorGold, 1.4f, IsAnswer: false),
                        new TeachingCallout(p2, isOdd ? "左塔(摊+扇)" : "左塔(双扇)", ColorCyan, 1.4f, IsAnswer: false),
                    ];
                },
                alternateNote: role => alphaSet.Contains(role) == isAGroupRound
                    ? "换角色：轮到你当【闲人】时绝不能踩进塔圈——T/H去左塔外引扇形与分摊，近/远去右塔外分摊与躲钢铁。"
                    : "换角色：轮到你【踩塔】时按头顶标记进对应塔——奇数轮摊+扇左塔/钢+摊右塔，偶数轮双扇左塔/双钢右塔。",
                principle: TowerRefreshRule(roundIdx + 1),
                visuals: (_, _, _) =>
                {
                    var (d1, d2) = fs.GetTowers(roundIdx);
                    var p1 = d1.Apply(new Placement(new Vector3(0f, 0f, -8f), 0f)).Position;
                    var p2 = d2.Apply(new Placement(new Vector3(0f, 0f, -8f), 0f)).Position;
                    return
                    [
                        new TeachingVisual.Circle(p1, 3.0f, FillAmber, BorderAmber, isOdd ? "右塔(钢+摊)" : "右塔(双钢)"),
                        new TeachingVisual.Circle(p2, 3.0f, FillCyan, BorderCyan, isOdd ? "左塔(摊+扇)" : "左塔(双扇)"),
                    ];
                });

            if (!isOdd)
            {
                var e = endIdx;
                var isPast = fs.EndAttacks[e] == EndAttack.PastsEnd;
                var endStart = roundEnds[roundIdx];
                var endDur = e < 3 ? (roundStarts[roundIdx + 1] - endStart) : 11.8f;

                ExplainP2(
                    tf + endStart,
                    endDur,
                    e < 3 ? $"消灭之脚 {e + 1}/4 · {(isPast ? "过去终结" : "未来终结")}" : $"最终消灭之脚 4/4 · {(isPast ? "过去终结" : "未来终结")}",
                    watchGuide: e < 3
                        ? new TeachingWatchGuide(
                            "回忆刚才偶数轮BOSS读条名（过去终结 / 未来终结）+ 看新双塔方向",
                            "口诀【过去塔之间，未来塔对面】：全员集合把分身180°半场刀统一引向安全区",
                            WatchAnchorKind.Boss, AnchorTag: "回忆读条：过去 / 未来终结")
                        : new TeachingWatchGuide(
                            "8塔全清！先去A点集合，回忆第8轮读条（过去终结 / 未来终结）",
                            "过去终结(砍背) → 留在A点不动 ｜ 未来终结(砍正) → 引导完开疾跑对穿去C点",
                            WatchAnchorKind.Boss, AnchorTag: "回忆第8轮读条：留A / 穿C"),
                    watchFor: $"刚才偶数轮读条是【{(isPast ? "过去终结 → 分身砍背面半场" : "未来终结 → 分身砍正面半场")}】！",
                    rule: e < 3
                        ? "口诀【过去塔之间，未来塔对面】：全员抱团统一引导分身冲锋面向，把180°半场刀全劈向安全空白区！"
                        : "8塔全部结束！全员先去【A点】抱团引导分身：过去终结留在A点不动，未来终结引导完立刻开疾跑对穿去【C点】！",
                    instruction: role => e < 3
                        ? $"推导：读条【{(isPast ? "过去终结(砍背面)" : "未来终结(砍正面)")}】→ {Seat(role)}跟全团立刻去新双塔【{(isPast ? "之间" : "对面")}】高亮位集合！"
                        : $"推导：8塔结束全员A点集合，因读条是【{(isPast ? "过去终结(砍背面)" : "未来终结(砍正面)")}】→ {Seat(role)}{(isPast ? "稳稳留在A点不动即可！" : "引导后立刻开疾跑对穿去C点躲正面刀！")}！",
                    destinationLabel: _ => e < 3
                        ? (isPast ? "过去：新塔之间" : "未来：新塔对面")
                        : (isPast ? "过去：留在A点" : "未来：对穿去C点"),
                    actionBadge: _ => e == 3 && !isPast ? "[疾跑] 未来终结！A点引导后立刻对穿去C点！" : null,
                    alternateNote: _ => isPast
                        ? "换读条：若是【未来终结】(砍正面)，偶数轮后改去新双塔【对面】集合，8塔后A点引导完立刻对穿去C点！"
                        : "换读条：若是【过去终结】(砍背面)，偶数轮后改去新双塔【之间】集合，8塔后A点引导完留在A点不动！",
                    principle: "分身会冲向人群位置劈180°半场刀：过去终结砍分身背面，站“新塔之间”让它把刀往场外劈；未来终结砍分身正面，站“新塔对面”才不会被反手切到！");
            }
        }

        // Light of Judgment
        ExplainP2(
            tf + 109.0f, 14.5f,
            "遗弃末世结束 · 制裁之光",
            watchGuide: new TeachingWatchGuide(
                "确认状态栏【咏唱危机】已全部清零 + 吃全屏AOE「制裁之光」",
                "全员回场中吃群减群抬，准备抬头看神凯夫卡单翼与异三角",
                WatchAnchorKind.SelfStatus, AnchorTag: "确认咏唱危机清零"),
            watchFor: "读条全屏AOE【制裁之光】，同时检测全员4层【咏唱危机】是否全部清空！",
            rule: "全员回场中吃群减与群抬，准备迎接 P2 最后的压轴机制【破坏之翼 + 异三角】。",
            instruction: role => $"{Seat(role)}：回中集合吃【制裁之光】抬血减伤，准备看BOSS单侧翅膀与第1轮金三角！",
            principle: "【制裁之光】既是一发高伤全屏AOE，也是8轮双人塔的期末验收——只要有任何1人还剩【咏唱危机】就会直接团灭。");

        // Trine + First Wings
        ExplainP2(
            142.0f, 10.4f,
            "破坏之翼·单翼 + 记第1轮异三角",
            watchGuide: new TeachingWatchGuide(
                "①看神凯夫卡哪边翅膀发光 ②余光记牢场边最先亮起的【3个①轮金三角】",
                "哪边翅膀亮砍哪半场 → 躲对面半场；躲完回场中盯牢①轮3个金三角",
                WatchAnchorKind.Boss, AnchorTag: "看BOSS发光翅膀 + 记①轮三角"),
            watchFor: $"盯两件事：①BOSS单侧翅膀发光（本把{(state.FirstWingsEastUnsafe ? "东翼发光打东半场 → 去西躲" : "西翼发光打西半场 → 去东躲")}）；②记住场边最先亮起的【3个第1轮金三角】！",
            rule: "先去不发光的半场躲单翼半场刀，同时用余光锁定第1轮3个三角角（等下第1轮一炸就穿进去躲第2/3轮！）。",
            instruction: role => $"推导：看到{(state.FirstWingsEastUnsafe ? "东翼发光(打东)" : "西翼发光(打西)")} → {Seat(role)}先躲去【{(state.FirstWingsEastUnsafe ? "西(左)半场" : "东(右)半场")}】，同时盯牢场上标着【①轮三角】的位置！",
            destinationLabel: _ => state.FirstWingsEastUnsafe ? "躲单翼(西半场)" : "躲单翼(东半场)",
            callouts: _ =>
            {
                var list = new List<TeachingCallout>(4)
                {
                    new(new Vector3(state.FirstWingsEastUnsafe ? 10f : -10f, 0f, 0f),
                        state.FirstWingsEastUnsafe ? "东半场危险!" : "西半场危险!", ColorCoral, 1.6f, IsAnswer: true),
                };
                foreach (var idx in state.TrineWave1Indices)
                {
                    var c = UmadP2FullState.OuterTrines[idx].Center;
                    list.Add(new TeachingCallout(new Vector3(c.X, 0f, c.Y), "①轮三角", ColorGold, 1.1f, IsAnswer: false));
                }
                return list;
            },
            alternateNote: _ => "记住单翼看翅口诀：哪边翅膀亮就砍哪半场，直接跑去对面半场躲，同时记住第1轮3个三角位置！",
            principle: "【破坏之翼·单翼】劈掉发光侧整半场；同时落下的【异三角】按 3→1→3 顺序连炸3轮，先记首轮空位，再避开后续钢铁的边缘。",
            visuals: (_, _, _) =>
            {
                var dangerHeading = state.FirstWingsEastUnsafe ? MathF.PI / 2f : -MathF.PI / 2f;
                var list = new List<TeachingVisual>(5)
                {
                    new TeachingVisual.Cone(Vector3.Zero, dangerHeading, MathF.PI / 2f, 20.5f, FillDanger, BorderDanger, state.FirstWingsEastUnsafe ? "东半场危险!" : "西半场危险!"),
                };
                foreach (var idx in state.TrineWave1Indices)
                {
                    var c = UmadP2FullState.OuterTrines[idx].Center;
                    list.Add(new TeachingVisual.Circle(new Vector3(c.X, 0f, c.Y), 3.0f, FillAmber, BorderAmber, "①轮三角", IsAnswer: false));
                }
                return list;
            });

        // Trine Resolve + Double Wings
        var trine = UmadP2FullAi.TrineSpots(state.TrineWave1Indices, state.TrineWave2Index, state.TrineCenterIsRight);
        var phaseStart = world.Events.Elapsed - timeShift;
        Vector3 NearPoint() => Ground(world.Events.Elapsed - phaseStart < UmadP2FullAi.TrineAdjustTime ? trine.Entry : trine.Near);
        static Vector3 Ground(Vector2 v) => new(v.X, 0, v.Y);
        var farPoint = Ground(trine.Far);
        var partyPoint = Ground(trine.Party);

        ExplainP2(
            152.4f, 10.5f,
            "异三角穿炸 + 破坏之翼·双翼（远近死刑）",
            watchGuide: new TeachingWatchGuide(
                "记首轮三个三角，等第一轮钢铁炸完再进",
                "双T从A逆时针(含A)，人群从A顺时针(不含A)。MT靠内避钢铁，ST贴边，六人往内一环。",
                WatchAnchorKind.ArenaEdge, AnchorTag: "首轮三角"),
            watchFor: "单翼后回场中，首轮钢铁炸完再进。看清场中三角和相邻钢铁。",
            rule: "双T从A逆时针(含A)，人群从A顺时针(不含A)。从近到远依次为 MT、六人、ST。",
            instruction: role => role switch
            {
                PartyRole.MainTank => "MT 进双 T 区靠内引导最近，避开场中三角，开减伤。" +
                    (trine.Entry != trine.Near ? "先停在首轮空位，等相邻第二轮炸完再向空档补位。" : "别往还没炸的顶点靠。"),
                PartyRole.OffTank => "ST 进双 T 区贴边引导最远，远离 MT，开减伤。",
                _ => $"{Seat(role)}跟六人组从场边往内一环集合，比 MT 远、比 ST 近。等双翼锁定再回中。",
            },
            destinationLabel: role => role switch
            {
                PartyRole.MainTank => "MT近死刑位",
                PartyRole.OffTank => "ST最远贴边位",
                _ => "人群内一环",
            },
            callouts: role =>
            [
                new TeachingCallout(NearPoint(), "MT 近", role == PartyRole.MainTank ? ColorGreen : ColorCyan, IsAnswer: true),
                new TeachingCallout(farPoint, "ST 远", role == PartyRole.OffTank ? ColorGreen : ColorCyan, IsAnswer: true),
                new TeachingCallout(partyPoint, "六人内一环", IsTank(role) ? ColorCyan : ColorGreen, IsAnswer: true),
            ],
            principle: "按到凯夫卡的距离选最近和最远两人，和仇恨无关。两次死刑各自有范围，双 T 要分开。",
            visuals: (role, _, _) =>
            [
                new TeachingVisual.Circle(NearPoint(), 0.7f, role == PartyRole.MainTank ? FillSafe : FillCyan, role == PartyRole.MainTank ? BorderSafe : BorderCyan, "MT 近"),
                new TeachingVisual.Circle(farPoint, 0.7f, role == PartyRole.OffTank ? FillSafe : FillCyan, role == PartyRole.OffTank ? BorderSafe : BorderCyan, "ST 远"),
                new TeachingVisual.Circle(partyPoint, 1.2f, IsTank(role) ? FillCyan : FillSafe, IsTank(role) ? BorderCyan : BorderSafe, "六人内一环"),
            ]);

        // Second Embrace + Enrage Burn
        ExplainP2(
            162.9f, 12.0f,
            "P2 收尾 · 终末双腕 & 压至 1 HP",
            watchGuide: new TeachingWatchGuide(
                "看最后一次「终末双腕」死刑与神凯夫卡血条",
                "按单吃或分摊安排处理双腕，全员全力压至 1 HP（P1解谜全成即进入真P3）",
                WatchAnchorKind.Boss, AnchorTag: "看双腕死刑与BOSS血条"),
            watchFor: "最后一次【终末双腕】死刑，紧接着检测神凯夫卡是否被打至 1 HP！",
            rule: $"{EmbracePlan(state.SecondUltimateEmbrace)}，全员全力倾泻输出把神凯夫卡打至 1 HP，即可正式踏入真 P3 双神战！",
            instruction: role => IsTank(role)
                ? $"{Seat(role)}：最后一次【终末双腕】按本轮安排，{EmbracePlan(state.SecondUltimateEmbrace)}，同时全力压血至 1 HP 进 P3！"
                : $"{Seat(role)}：BOSS南侧背后全力输出压至 1 HP 转场进 P3！",
            principle: "狂暴读条结束前把神凯夫卡压至 1 HP 且 P1 三重解谜全部成功，就会打破幻象进入真 P3（艾克斯迪斯 & 卡奥斯）。");
    }

    private static string ForsakenMarkCn(uint lockon) => lockon switch
    {
        LockonId.ForsakenStack => "分摊(驱动)",
        LockonId.ForsakenCone => "扇形(波动)",
        LockonId.ForsakenChariot => "钢铁(散碎)",
        _ => "待定",
    };

    private static string ForsakenMarkShort(uint lockon) => lockon switch
    {
        LockonId.ForsakenStack => "分摊",
        LockonId.ForsakenCone => "扇形",
        LockonId.ForsakenChariot => "钢铁",
        _ => "塔",
    };

    // ===================== PHASE 3 LIVE LESSONS =====================

    internal static void AttachP3(UmadP3FullState state, SimWorld world, float timeShift = 0f, float endFightTime = float.MaxValue)
    {
        var t = world.Teaching;
        t.SetOverview(OverviewForStage(3));

        const float t0 = UmadP3FullScenario.PreTargetableDurationSec;
        const float lc = t0 + UmadP3FullScenario.LimitCutBaseSec;
        const float bh = t0 + UmadP3FullScenario.BlackHoleBaseSec;
        var bhState = state.BlackHole;
        var prioritySeats = state.BuildBlackHolePrioritySeats();

        void ExplainP3(
            float fromFightTime,
            float duration,
            string title,
            string watchFor,
            string rule,
            Func<PartyRole, string> instruction,
            Func<PartyRole, Vector3?>? destination = null,
            Func<PartyRole, string?>? destinationLabel = null,
            Func<PartyRole, TeachingFacing?>? facing = null,
            Func<PartyRole, string?>? actionBadge = null,
            Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
            float quizRevealSeconds = 2.4f,
            Func<PartyRole, string?>? alternateNote = null,
            string principle = "",
            Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
            TeachingWatchGuide? watchGuide = null)
            => ExplainShifted(t, timeShift, endFightTime, fromFightTime, duration, title, watchFor, rule, instruction,
                destination, destinationLabel, facing, actionBadge, callouts, quizRevealSeconds, alternateNote,
                principle, visuals, watchGuide: watchGuide);

        var firePos = UmadP3FullState.OnCircle3(UmadP3FullState.SpotHeading(state.FireSpot), 14f);
        var waterPos = UmadP3FullState.OnCircle3(UmadP3FullState.SpotHeading(state.WaterSpot), 14f);
        var windPos = UmadP3FullState.OnCircle3(UmadP3FullState.SpotHeading(state.WindSpot), 14f);

        IReadOnlyList<TeachingCallout> CrystalCallouts(PartyRole _) =>
        [
            new TeachingCallout(firePos, "[火] 火水晶(夜音6人分摊)", ColorCoral, 2.0f, IsAnswer: false),
            new TeachingCallout(waterPos, "[水] 蓝水晶(艾克斯迪斯放钢铁)", ColorCyan, 2.0f, IsAnswer: false),
            new TeachingCallout(windPos, "[风] 风水晶", ColorGreen, 2.0f, IsAnswer: false),
        ];

        string FireSide(PartyRole role) =>
            $"{(IsDps(role) ? "顺时针" : "逆时针")}45°，{SpotNames8[state.FireSpreadSpot(role)]}方向";

        // Decisive Battle 1
        ExplainP3(
            0.5f, t0 + 5.5f,
            "P3 开场 · 决战（双神防火墙）",
            watchGuide: new TeachingWatchGuide(
                "看西侧卡奥斯 / 东侧艾克斯迪斯站位与「决战」赋予的 α / β 防火墙",
                "按约定靠近目标，结算后看状态：α 打卡奥斯，β 打艾克斯迪斯",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看双神站位与 α/β 防火墙"),
            watchFor: "西侧卡奥斯和东侧艾克斯迪斯同时读条【决战】。按约定分两组，每组 1T1H2D。",
            rule: "结算后以自己的 α / β 状态为准。艾克斯迪斯开始读条钢铁【暴雷】时，首次防火墙解除。",
            instruction: role =>
            {
                var chaosSide = role == state.Decisive1ChaosTank || role is PartyRole.ShieldHealer or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;
                return $"{Seat(role)}预定靠近【{(chaosSide ? "西侧卡奥斯(α)" : "东侧艾克斯迪斯(β)")}】。结算后按实际防火墙选择目标。";
            },
            principle: "练习中全员存活时，按职能取离卡奥斯最近的 1T、1H、2D 拿 α，其余拿 β。双奶站同侧也会分组。α 只能打卡奥斯，β 只能打艾克斯迪斯。");

        // Bowels of Agony intro
        ExplainP3(
            t0 + 17.0f, 9.5f,
            "一运 · 深层痛楚（夜音式 · 认准火水晶！）",
            watchGuide: new TeachingWatchGuide(
                "①环视场边找出红色【火水晶】与对面蓝水晶 ②看状态栏有无火点名与顺/逆风",
                "夜音式：2火点名去火水晶±45°单炸(TN逆/DPS顺)，其余6人火水晶抱团；记住顺逆风",
                WatchAnchorKind.ArenaEdge, AnchorTag: "绕场找红【火水晶】+ 看状态栏"),
            watchFor: $"场周刷出火({SpotNames8[state.FireSpot]})/水/风三水晶，同时全员获得水/火/风DEBUFF（本把【{(state.FireFirst ? "火先炸、水后炸" : "水先炸、火后炸")}】）。",
            rule: "艾克斯迪斯先拉至蓝水晶放钢铁，卡奥斯拉至红水晶。2个火点名去火水晶两侧±45°分散，其余6人火水晶处6人抱团！",
            instruction: role =>
            {
                var elem = state.HasFire(role) ? "【混沌之炎(火点名)】→ 稍后去火水晶两侧±45°单人分散！"
                    : state.HasWater(role) ? "【混沌之水】→ 夜音直接跟人群去火水晶6人抱团！"
                    : "无水火→ 夜音直接跟人群去火水晶6人抱团！";
                var wind = state.Winds[role] == Wind.Headwind ? "混沌之风(小人背面→稍后真空波背对)" : "混沌之逆风(小人正面→稍后真空波面对)";
                var pull = role == state.Decisive1ExdeathTank
                    ? $"先把艾克斯迪斯拉到蓝水晶({SpotNames8[state.WaterSpot]})放钢铁，看到暴雷读条锁定再回位。"
                    : role == state.Decisive1ChaosTank ? "把卡奥斯拉到红水晶，稳定朝向。" : "";
                return $"{Seat(role)}：{pull}{elem} 记住{wind}。";
            },
            callouts: CrystalCallouts,
            principle: "一运原本需要水火互吃水晶击退极易减员，鸟野采用【夜音式】直接把6人全集中到火水晶硬吃，只把2个5m圆形AOE【火点名】拉到火水晶±45°单炸，大幅降低失误率！");

        // Short debuff resolution
        ExplainP3(
            t0 + 26.5f, 16.5f,
            "一运 · 第1轮水火（夜音火水晶站位）",
            watchGuide: new TeachingWatchGuide(
                "以场边红色【火水晶】为基准，核对状态栏自己有无「混沌之炎(火点名)」",
                "火点名去火水晶±45°分散(TN逆45° / DPS顺45°) ｜ 无火(含水点名)火水晶6人抱团",
                WatchAnchorKind.ArenaEdge, AnchorTag: "认准【火水晶】与自身火点名"),
            watchFor: "拉艾克斯迪斯的T先去蓝水晶，暴雷读条锁定后返回。先躲艾克斯迪斯脚下大钢铁【暴雷】，紧接着结算第1轮水/火！",
            rule: "2火点名站火水晶两侧±45°分散（TN逆时针45°、DPS顺时针45°），其余6人紧贴火水晶抱团分摊！",
            instruction: role => (role == state.Decisive1ExdeathTank ? $"先拉到蓝水晶({SpotNames8[state.WaterSpot]})，暴雷读条锁定后回位。" : "") +
                (state.HasFire(role)
                ? $"推导：{Seat(role)}带【混沌之炎(5m圆AOE)】→ 必须离开人群，去火水晶【{FireSide(role)}】单人分散！"
                : $"推导：{Seat(role)}没被点火→ 直接贴紧【火水晶({SpotNames8[state.FireSpot]})】与队友6人抱团分摊！"),
            destinationLabel: role => state.HasFire(role) ? "火单人分散(±45°)" : "火水晶6人分摊",
            callouts: CrystalCallouts,
            alternateNote: role => state.HasFire(role)
                ? "换点名：若没被点火（水点名或无水火），直接站火水晶处6人抱团即可。"
                : "换点名：若被点【混沌之炎】，必须去火水晶两侧±45°单人分散（TN逆45°/DPS顺45°），切忌进人群炸队友。",
            principle: "火点名是5m单人AOE+魔易伤，贴到人群必杀队友；其余6人在火水晶抱团能安全吃满后续分摊伤害。");

        // Thunder 1 solo TB
        ExplainP3(
            t0 + 43.0f, 11.6f,
            "一运 · 暴雷（双连近死刑）",
            watchGuide: new TeachingWatchGuide(
                "看艾克斯迪斯读条「暴雷」(对离他最近的1人连劈2次8m范围死刑)",
                "单吃T贴近艾克斯迪斯开无敌吃两下；其余7人远离艾克斯迪斯 10m 以上防溅射",
                WatchAnchorKind.Boss, AnchorTag: "看艾克斯迪斯读条【暴雷】"),
            watchFor: "艾克斯迪斯读条【暴雷】，将对离他最近的1名目标连砸2次 8m 范围魔法死刑！",
            rule: $"由 {Seat(state.Thunder1SoloTank)} 贴近艾克斯迪斯开无敌单吃两下，其余7人留在火水晶附近远离艾克斯迪斯 10m 以上！",
            instruction: role => (role == state.Thunder1SoloTank
                ? $"你是本轮暴雷单吃T({Seat(role)})：贴近艾克斯迪斯开无敌单吃两下【暴雷】！"
                : $"{Seat(role)}：留在火水晶附近安全输出，务必离艾克斯迪斯 10m 以上防吃 8m 死刑溅射！") + (role == state.Decisive1ExdeathTank ? "双连结束后把艾克斯迪斯拉回红水晶与卡奥斯重合。" : ""),
            principle: "【暴雷】锁定离艾克斯迪斯最近的人连劈2次8m范围死刑，只要其他人离远、由单吃T贴近开无敌就能零压力化解。");

        // Implosion
        var isLong1 = state.ImplosionAttack == ActionId.LongitudinalImplosion;
        ExplainP3(
            t0 + 54.6f, 12.0f,
            $"一运 · {(isLong1 ? "经度聚爆（先前后→后左右）" : "纬度聚爆（先左右→后前后）")}",
            watchGuide: new TeachingWatchGuide(
                "盯卡奥斯读条名（经度聚爆 / 纬度聚爆）与他的身体朝向！",
                "经度=先打前后(先躲左右→一炸穿前后) ｜ 纬度=先打左右(先躲前后→一炸穿左右)",
                WatchAnchorKind.Boss, AnchorTag: "看卡奥斯读条：经度 / 纬度聚爆"),
            watchFor: $"盯卡奥斯读条：【{(isLong1 ? "经度聚爆 → 先劈前后90°扇形，2秒后劈左右！" : "纬度聚爆 → 先劈左右90°扇形，2秒后劈前后！")}】",
            rule: "先站安全侧躲第1刀，第1刀爆炸特效一闪立刻 90° 切进刚才劈过的位置躲第2刀！",
            instruction: role => $"推导：读条【{(isLong1 ? "经度聚爆" : "纬度聚爆")}】→ {Seat(role)}先去卡奥斯【{(isLong1 ? "左右侧" : "前后侧")}】躲第1刀，一炸立刻穿去【{(isLong1 ? "前后侧" : "左右侧")}】躲第2刀！",
            destinationLabel: _ => isLong1 ? "先左右→再前后" : "先前后→再左右",
            alternateNote: _ => isLong1
                ? "换读条：若是【纬度聚爆】(先打左右后打前后)，走位反过来——先站前后再穿左右！"
                : "换读条：若是【经度聚爆】(先打前后后打左右)，走位反过来——先站左右再穿前后！",
            principle: "卡奥斯十字双连扇形：经度=南北(前后)先打，纬度=东西(左右)先打，两刀间隔仅2秒，必须第1刀刚炸就穿入。",
            visuals: (_, _, _) =>
            {
                var origin = state.Objects.Chaos?.Position ?? Vector3.Zero;
                var rot = state.Objects.Chaos?.Rotation ?? 0f;
                var firstRot = rot + (isLong1 ? 0f : MathF.PI / 2f);
                return
                [
                    new TeachingVisual.Cone(origin, firstRot, MathF.PI / 4f, 22f, FillDanger, BorderDanger, "① 先打这侧"),
                    new TeachingVisual.Cone(origin, firstRot + MathF.PI, MathF.PI / 4f, 22f, FillDanger, BorderDanger, "① 先打这侧"),
                ];
            });

        // Long debuff resolution
        ExplainP3(
            t0 + 66.6f, 4.2f,
            "一运 · 第2轮水火结算（同第1轮站位）",
            watchGuide: new TeachingWatchGuide(
                "看状态栏长水/火倒计时即将归零，立刻归位到火水晶！",
                "照搬第1轮夜音站位：2火点名去火水晶±45°分散，其余6人火水晶抱团",
                WatchAnchorKind.ArenaEdge, AnchorTag: "回火水晶夜音站位"),
            watchFor: "第2轮水/火即将结算！站位与第1轮完全相同。",
            rule: "2火点名去火水晶±45°分散，其余6人继续火水晶6人抱团！",
            instruction: role => state.HasFire(role)
                ? $"{Seat(role)}是火点名→ 回火水晶【{FireSide(role)}】分散！"
                : $"{Seat(role)}→ 回火水晶6人抱团分摊！",
            callouts: CrystalCallouts,
            principle: "长倒计时的水/火此时结算，照搬第1轮的夜音火水晶站位即可。");

        // Umbra Smash + Clone observation
        ExplainP3(
            lc + 0.0f, 11.2f,
            "一运 · 本影爆碎 & 记麻将分身起点",
            watchGuide: new TeachingWatchGuide(
                "扫视场边！记住第1个凯夫卡分身从哪个标点现身、按顺还是逆时针刷出！",
                "远诱拉本影爆碎后回人群吃T LB3；默念分身起点与方向（麻将要去对面按反方向排）",
                WatchAnchorKind.ArenaEdge, AnchorTag: "盯场边麻将分身起点与方向"),
            watchFor: $"①{Seat(state.BaitRole)}最远引导【本影爆碎】；②盯紧场边凯夫卡分身从【{SpotNames8[state.StartSpot]}】按【{(state.Clockwise ? "顺时针" : "逆时针")}】依次现身！",
            rule: "大团在火水晶内侧抱团吃坦克LB3；务必记住分身起点与方向，稍后麻将冲锋要按【对面+反方向】排！",
            instruction: role => role == state.BaitRole
                ? $"你是远诱({Seat(role)})：先去火水晶正对面场边引导【本影爆碎】超级跳，锁定后立刻开疾跑回人群吃T的LB3！"
                : role == state.TankLbRole
                    ? $"你是LB3坦克({Seat(role)})：先调整顺逆风面向，真空波读条结束前开启【坦克LB3】，覆盖击退后的龙卷风！"
                    : $"{Seat(role)}：回火水晶内侧抱团吃T的LB3，同时在心里默念分身起点【{SpotNames8[state.StartSpot]}·{(state.Clockwise ? "顺时针" : "逆时针")}】！",
            principle: "【本影爆碎】会跳向全场最远目标砸距离衰减AOE，拉到对面场边就能保大团；同时分身刷出的顺序决定稍后1~8号麻将的冲锋方向！");

        // Vacuum Wave Facing Check
        ExplainP3(
            lc + 11.2f, 6.4f,
            "一运 · 真空波击退（严格对准顺/逆风朝向！）",
            watchGuide: new TeachingWatchGuide(
                "看自己状态栏风图标的小人朝向 + 艾克斯迪斯读条【真空波】！",
                "小人背面=混沌之风 → 背对艾克斯迪斯 ｜ 小人正面=混沌之逆风 → 面对艾克斯迪斯（左右各45°内）",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏风图标(小人正面/背面)"),
            watchFor: "艾克斯迪斯读条【真空波】全屏击退！盯紧自己身上风图标的小人朝向！",
            rule: "【小人背面=混沌之风 → 背对艾克斯迪斯；小人正面=混沌之逆风 → 面对艾克斯迪斯】，正背各允许左右45°，侧身不能消风！",
            instruction: role => state.Winds[role] == Wind.Headwind
                ? $"推导：{Seat(role)}身上是【混沌之风(小人背面)】→ 立刻按地面箭头【背对艾克斯迪斯】吃击退消风！"
                : $"推导：{Seat(role)}身上是【混沌之逆风(小人正面)】→ 立刻按地面箭头【面对艾克斯迪斯】吃击退消风！",
            facing: role => new TeachingFacing(
                state.Objects.Exdeath?.Position ?? Vector3.Zero,
                Away: state.Winds[role] == Wind.Headwind,
                state.Winds[role] == Wind.Headwind ? "混沌之风：背对艾克斯迪斯" : "混沌之逆风：面对艾克斯迪斯"),
            actionBadge: role => (role == state.TankLbRole ? "先对准面向再开坦克LB3！" : "") + (state.Winds[role] == Wind.Headwind ? "[击退] 混沌之风！立刻【背对】艾克斯迪斯！" : "[击退] 混沌之逆风！立刻【面对】艾克斯迪斯！"),
            alternateNote: role => state.Winds[role] == Wind.Headwind
                ? "换点名：若抽到【混沌之逆风(小人正面图标)】，则必须改为【面对】艾克斯迪斯吃击退。"
                : "换点名：若抽到【混沌之风(小人背面图标)】，则必须改为【背对】艾克斯迪斯吃击退。",
            principle: "身上的顺/逆风DEBUFF必须借【真空波】击退以正确朝向解除：朝向对=正常小击退且消风，朝向错=击退翻倍直接飞下场摔死！");

        ExplainP3(
            lc + 17.6f, 3.15f,
            "一运 · 夜音式八人分摊",
            watchGuide: new TeachingWatchGuide(
                "击退后看大团位置、坦克LB3和头顶麻将号",
                "去场中偏卡奥斯一侧，八人集合。风伤结算后再去自己的麻将位。",
                WatchAnchorKind.SelfStatus, AnchorTag: "先看减伤和风伤，再跑麻将"),
            watchFor: "击退落地后看卡奥斯和坦克LB3。麻将亮起仍要留在团里！",
            rule: "鸟野八人抱团吃龙卷风，每人都会被点名。等风伤结算再散开去麻将位。",
            instruction: role => $"{Seat(role)}：靠场中、卡奥斯一侧集合，{(role is PartyRole.ShieldHealer or PartyRole.RegenHealer ? "确认盾和减伤，风伤后抬血。" : "别提前跑麻将。")}",
            destination: _ => UmadP3FullAi.CycloneCenter(state),
            destinationLabel: _ => "八人分摊",
            actionBadge: _ => "[龙卷风] 抱团等伤害结算",
            quizRevealSeconds: 0.5f,
            principle: "本练习采用八人一起分摊的变体。单吃致命，提前离队也会增加其余队友的负担。");

        // Limit Cut Numbers
        ExplainP3(
            lc + 20.75f, 12.65f,
            "一运 · 麻将冲锋（1~8号贴死场边！）",
            watchGuide: new TeachingWatchGuide(
                "看自己头顶 1~8 号麻将数字，回想刚才场边分身的起点与顺/逆时针方向！",
                "消风后从起点对面反向数，1号偏22.5°，之后每号隔45°，贴场边",
                WatchAnchorKind.SelfStatus, AnchorTag: "看头顶 1~8 号麻将 + 贴死场边"),
            watchFor: "龙卷风已结算，按头顶麻将号贴边，准备连续8次直线距离衰减冲锋！",
            rule: $"口诀【起点({SpotNames8[state.StartSpot]})的正对面({SpotNames8[UmadP3FullState.Mod8(state.StartSpot + 4)]})，按{(state.Clockwise ? "逆时针(与分身相反)" : "顺时针(与分身相反)")}数】。1号偏22.5°，之后每号隔45°，贴19m场边。",
            instruction: role =>
            {
                var num = 0;
                for (var k = 0; k < state.Numbers.Count; k++)
                    if (state.Numbers[k] == role) { num = k + 1; break; }
                var from = UmadP3FullState.Mod8(state.ChargeSpot(num - 1) + 4);
                var to = UmadP3FullState.Mod8(from - state.PlacementStep);
                return $"{num}号麻将：从起点对面{(state.Clockwise ? "逆时针" : "顺时针")}数第{num}个空隙，站【{SpotNames8[from]}与{SpotNames8[to]}之间】贴边。";
            },
            destinationLabel: role =>
            {
                var num = 0;
                for (var k = 0; k < state.Numbers.Count; k++)
                    if (state.Numbers[k] == role) { num = k + 1; break; }
                return $"{num}号麻将贴边位";
            },
            principle: "凯夫卡会从分身起始点按反方向对1~8号依次发动12m宽直线距离衰减冲锋——不贴死19m最外边缘拉满距离就会被直接撞死，站错格还会把队友连带撞死！");

        // Post-LC Thunder + Decisive Battle 2 + Thunder 3
        ExplainP3(
            lc + 33.4f, 9.2f,
            "暴雷换T死刑（远离艾克斯迪斯）",
            watchGuide: new TeachingWatchGuide(
                "看艾克斯迪斯读条双连「暴雷」(对最近目标8m范围死刑)",
                "双T交替贴近艾克斯迪斯吃两下；非T立刻远离艾克斯迪斯 10m 以上防溅射",
                WatchAnchorKind.Boss, AnchorTag: "远离艾克斯迪斯【暴雷】"),
            watchFor: "艾克斯迪斯读条双连【暴雷】（对最近目标2连8m范围死刑）。",
            rule: "双T交替靠近艾克斯迪斯吃两下暴雷，其余6人立刻远离艾克斯迪斯 10m 以上防溅射！",
            instruction: role => IsTank(role)
                ? $"你是T({Seat(role)})：{(role == state.Thunder2FirstTank ? "先贴近艾克斯迪斯吃第1下暴雷，吃完立刻拉远换出" : "先离远躲第1下，第1下炸完立刻贴进吃第2下暴雷")}！"
                : $"{Seat(role)}：远离艾克斯迪斯至少 10m，同时准备下一波第2次【决战】拿永久防火墙！",
            principle: "麻将结束后无缝接一次双连近死刑【暴雷】，非T贪输出贴近艾克斯迪斯会被8m范围直接炸死。");

        ExplainP3(
            lc + 42.6f, 17.2f,
            "第2次决战（永久防火墙）& 暴雷",
            watchGuide: new TeachingWatchGuide(
                "看第2次【决战】永久防火墙站位 + 随后的艾克斯迪斯双连「暴雷」",
                "先按分组靠近目标，结算后核对 α / β。非 T 立刻远离艾克斯迪斯 10m 防暴雷",
                WatchAnchorKind.Boss, AnchorTag: "拿永久防火墙 + 避开暴雷"),
            watchFor: "双神读条第2次【决战】（本次防火墙永久持续至一只BOSS倒下！），随后艾克斯迪斯再接一次【暴雷】！",
            rule: "再次确认状态：α 打卡奥斯，β 打艾克斯迪斯。结算后非 T 立刻远离艾克斯迪斯至少 10m 躲暴雷！",
            instruction: role =>
            {
                var chaosSide = role == state.Decisive2ChaosTank || role is PartyRole.ShieldHealer or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;
                return $"{Seat(role)}预定靠近【{(chaosSide ? "卡奥斯(α)" : "艾克斯迪斯(β)")}】。结算后核对状态，非 T 远离艾克斯迪斯 10m 防暴雷！";
            },
            principle: "第2次【决战】重新分组。全员存活时仍按职能分成两组 1T1H2D。防火墙持续到任一 BOSS 倒下。");

        // === P3 Phase 2: Black Hole ===
        string MarkNameOf(PartyRole role)
        {
            var idx = Array.IndexOf(prioritySeats, role);
            return idx switch
            {
                4 => "攻击1", 0 => "攻击2", 3 => "攻击3",
                5 => "锁链1", 1 => "锁链2", 7 => "锁链3",
                6 => "禁止1", 2 => "禁止2", _ => "?",
            };
        }

        string TetherSummaryOf(PartyRole role)
        {
            var idx = Array.IndexOf(prioritySeats, role);
            return idx switch
            {
                4 => "【攻击1】：第1波连拉①号两次 → 第2波拉①号解完土交锁1！",
                0 => "【攻击2】：第1波后半拉②号 → 第2波拉②号解完土交锁2！",
                3 => "【攻击3】：第2波全程拉③号解完土！",
                5 => "【锁链1】：第2波接攻1的①号 → 第3波拉①号解完土交禁1！",
                1 => "【锁链2】：第2波接攻2的②号 → 第3波拉②号解完土交禁2！",
                7 => "【锁链3】：第3波全程拉③号解完土！",
                6 => "【禁止1】：第3波接锁1的①号 → 第4波拉①号解完土回中！",
                2 => "【禁止2】：第3波接锁2的②号 → 第4波拉②号后再接①号并单带分边！",
                _ => "按头顶自动标点顺时针拉线！",
            };
        }

        IReadOnlyList<TeachingCallout> LiveBlackHoleCallouts(PartyRole _)
        {
            var north = bhState.ScenarioObjects.TetherSortFrom.RadiansFromNorth;
            var sorted = bhState.ScenarioObjects.Tethers
                .Where(x => x.A is not null)
                .OrderBy(x =>
                {
                    var p = x.A!.Position;
                    var d = (MathF.Atan2(p.X, -p.Z) - north) % MathF.Tau;
                    if (d < -0.05f) d += MathF.Tau;
                    if (d >= MathF.Tau - 0.05f) d = 0f;
                    return d < 0f ? 0f : d;
                })
                .ToList();
            var list = new List<TeachingCallout>(sorted.Count);
            string[] nums = ["①号黑洞", "②号黑洞", "③号黑洞"];
            uint[] cols = [ColorGold, ColorCyan, ColorViolet];
            for (var i = 0; i < sorted.Count && i < 3; i++)
                list.Add(new TeachingCallout(sorted[i].A!.Position, nums[i], cols[i], 2.0f, IsAnswer: false));
            return list;
        }

        ExplainP3(
            bh + 0.5f, 14.0f,
            "二运黑洞 · 地震1血 + 鸟野 HDT 标点",
            watchGuide: new TeachingWatchGuide(
                "看自己头顶自动 HDT 头标(攻123/锁123/禁12) + 团队列表谁带「混沌之泥土」",
                "奶妈优先抬满带泥土的治疗，等土易伤消失再抬第二人(防连爆)；全员按攻→锁→禁顺位各吃3次黑洞射线解土",
                WatchAnchorKind.SelfStatus, AnchorTag: "看头顶HDT头标 + 混沌之泥土"),
            watchFor: "①全员被【地震】打成1血并获【混沌之土】；②2人带【混沌之泥土】；③自动标上鸟野HDT头标（攻123/锁123/禁12）！",
            rule: "奶妈务必将2名【混沌之泥土】错开约3秒抬满（防连爆地震团灭）；全员记住头标按顺序吃满3次黑洞射线解土！",
            instruction: role =>
            {
                var hasAccretion = role == bhState.Roles[3] || role == bhState.Roles[7];
                var first = bhState.Roles[3];
                var second = bhState.Roles[7];
                if (IsHealer(second)) (first, second) = (second, first);
                var accNote = hasAccretion ? " 你带混沌之泥土，靠拢等单抬。" : "";
                if (IsHealer(role))
                    accNote += $" 泥土先单抬满{Seat(first)}，等土易伤消失（约3秒）再抬满{Seat(second)}，避免同时群抬满！";
                return $"推导：{Seat(role)}拿到 {TetherSummaryOf(role)}{accNote}";
            },
            principle: "【混沌之土】倒计时结束必死，唯一解法是吃满3次黑洞射线触发致死伤锁1血解除；【混沌之泥土】回满血会立刻炸全屏地震+2秒土易伤，两人同时抬满会瞬间炸团！");

        ExplainSlap(t, timeShift, endFightTime, state, bh + 14.5f, 10.2f, "响亮亮耳光 1", bhState.SlapAttacks[0] == ActionId.SlapHappy_Left);

        ExplainP3(
            bh + 24.7f, 14.8f,
            "黑洞第1波（攻1先拉① → 攻1+攻2双拉）",
            watchGuide: new TeachingWatchGuide(
                "以巨型凯夫卡为12点，顺时针数场边①②③号射线黑洞 + 避开场内静止干扰黑洞",
                "本波攻1拉①×2、攻2后半拉②：按安全位向外拉往场外射；其余人留场中别抢线",
                WatchAnchorKind.ArenaEdge, AnchorTag: "以巨型凯夫卡为12点找①②号黑洞"),
            watchFor: "以巨型凯夫卡为12点，场边顺时针刷出①②③号射线黑洞，场内刷出碰到会炸的静止干扰黑洞！",
            rule: "鸟野【一人一根线】：接线人优先顺时针约67°，有障碍按高亮位调整，必要时反向往场外射，绝不横穿场中扫队友！",
            instruction: role =>
            {
                var idx = Array.IndexOf(prioritySeats, role);
                return idx switch
                {
                    4 => $"推导：{Seat(role)}【攻击1】→ 先去接①号黑洞按安全位向外拉吃第1枪，接着再接一次①号拉外侧吃第2枪！",
                    0 => $"推导：{Seat(role)}【攻击2】→ 先在场中避开干扰黑洞，后半段立刻去接②号黑洞按安全位向外拉！",
                    _ => $"推导：{Seat(role)}【{MarkNameOf(role)}】→ 第1波还没轮到你！留在场中避开干扰黑洞，绝不靠近外圈抢攻1/攻2的线！",
                };
            },
            callouts: LiveBlackHoleCallouts,
            principle: "射线黑洞会连线最近玩家并朝他射出贯穿直线（每吃1次叠1层无之侵蚀，第3次解土）；优先顺时针约67°，避开干扰黑洞，必要时反向调整，确保射线不穿场中。");

        ExplainP3(
            bh + 39.5f, 10.2f,
            "暴雷单吃 + 诅咒敕令（绕卡奥斯身后）",
            watchGuide: new TeachingWatchGuide(
                "先看艾克斯迪斯「暴雷」，紧接着看卡奥斯正面朝向(诅咒敕令劈正面180°！)",
                "非T先远离艾克斯迪斯10m躲暴雷，随后立刻绕去卡奥斯背后安全半场",
                WatchAnchorKind.Boss, AnchorTag: "避开暴雷 → 绕卡奥斯背后"),
            watchFor: "先看艾克斯迪斯双连【暴雷】，紧接着看卡奥斯读条【诅咒敕令】（劈卡奥斯正面 180° 半场！）",
            rule: $"先远离艾克斯迪斯让 {Seat(state.Thunder4SoloTank)} 开无敌单吃两下暴雷，紧接着立刻绕到卡奥斯身后安全半场！",
            instruction: role => role == state.Thunder4SoloTank
                ? $"你是暴雷单吃T({Seat(role)})：先贴艾克斯迪斯开无敌吃两下暴雷，吃完立刻绕去卡奥斯身后躲【诅咒敕令】！"
                : $"{Seat(role)}：先远离艾克斯迪斯 10m 躲暴雷，随后立刻绕去卡奥斯背后躲 180° 正面半场刀！",
            principle: "黑洞间隙穿插的双BOSS组合技：近死刑暴雷 + 正面180°敕令，绕背即可同时避开。");

        ExplainSlap(t, timeShift, endFightTime, state, bh + 49.7f, 6.8f, "响亮亮耳光 2", bhState.SlapAttacks[1] == ActionId.SlapHappy_Left);

        ExplainP3(
            bh + 56.5f, 16.5f,
            "黑洞第2波（攻1/2/3先拉 → 锁1/2接力！）",
            watchGuide: new TeachingWatchGuide(
                "以凯夫卡为12点顺时针看①②③号黑洞 + 盯自己【混沌之土】是否锁1血解除！",
                "攻1/2/3先拉①②③；攻1/2解土立刻回中，锁1/锁2无缝接①②沿安全位向外拉",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看①②③号黑洞 + 混沌之土解土"),
            watchFor: "第2波3个黑洞连射3轮！攻1、攻2在身上【混沌之土】锁1血解除后立刻回中，由锁1、锁2无缝接力！",
            rule: "以凯夫卡为12点顺时针找①②③号黑洞沿安全位向外拉；无事人站场中别抢线、别撞干扰黑洞！",
            instruction: role =>
            {
                var idx = Array.IndexOf(prioritySeats, role);
                return idx switch
                {
                    4 => $"推导：{Seat(role)}【攻击1】→ 先拉①号黑洞吃满第3枪解土，一锁1血立刻回场中交给锁1！",
                    0 => $"推导：{Seat(role)}【攻击2】→ 拉②号黑洞连吃2枪解完土，一锁1血立刻回场中交给锁2！",
                    3 => $"推导：{Seat(role)}【攻击3】→ 全程稳拉③号黑洞外侧连吃3枪解完土再回中！",
                    5 => $"推导：{Seat(role)}【锁链1】→ 先场中待命，等攻1解完土回中立刻冲去接①号黑洞拉外侧！",
                    1 => $"推导：{Seat(role)}【锁链2】→ 先场中待命，等攻2解完土回中立刻冲去接②号黑洞拉外侧！",
                    _ => $"推导：{Seat(role)}【{MarkNameOf(role)}】→ 第2波不拉线，待在场中避开干扰黑洞！",
                };
            },
            callouts: LiveBlackHoleCallouts,
            principle: "吃满3次射线后【混沌之土】解除，再多吃射线就会真的暴毙！所以解完土必须立刻退回场中，把黑洞让给下一棒接力队友。");

        ExplainP3(
            bh + 73.0f, 15.5f,
            "诅咒敕令 + 凯夫卡趴桌直线 + 暴雷换T",
            watchGuide: new TeachingWatchGuide(
                "同时看卡奥斯正面(诅咒敕令) + 场边巨型凯夫卡趴桌中路直线 + 艾克斯迪斯暴雷",
                "先去卡奥斯背后且远离场中直线的侧边安全角；躲完非T立刻远离艾克斯迪斯 10m",
                WatchAnchorKind.WorldPoint,
                DynamicWorldAnchor: _ => state.Objects.Kefka is { } k ? k.Position + new Vector3(0f, 5.5f, 0f) : null,
                AnchorTag: "看场边巨型凯夫卡趴桌方向"),
            watchFor: "卡奥斯正面半场【诅咒敕令】+ 巨型凯夫卡趴桌打场中大直线【本色出演的我】，随后再接双连【暴雷】！",
            rule: "先跑到卡奥斯背后且远离场中直线的侧边安全角，躲完非T立刻远离艾克斯迪斯 10m 以上！",
            instruction: role => IsTank(role)
                ? $"你是T({Seat(role)})：先去侧边同时躲开敕令与凯夫卡场中直线，接着双T换位吃艾克斯迪斯双连【暴雷】！"
                : $"{Seat(role)}：立刻跑去卡奥斯身后侧边躲敕令+场中直线，躲完远离艾克斯迪斯 10m 躲暴雷！",
            principle: "巨型凯夫卡趴上场地正中会劈出极宽的中路直线，必须与卡奥斯正面180°叠加求交集安全侧边。");

        ExplainP3(
            bh + 88.5f, 20.5f,
            "黑洞第3波（锁1/2/3先拉 → 禁1/2接力！）",
            watchGuide: new TeachingWatchGuide(
                "以凯夫卡为12点顺时针看①②③号黑洞 + 盯自己【混沌之土】解土时机",
                "锁1/2/3先拉①②③；锁1/2解土回中由禁1/禁2接①②；已解土的攻组留场中勿抢线",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看①②③号黑洞 · 锁→禁接力"),
            watchFor: "第3波3个黑洞连射3轮：锁1/锁2/锁3先拉，锁1、锁2解完土立刻回中交给禁1、禁2接力！",
            rule: "照旧以凯夫卡为12点按安全位向外拉；已解完土的攻击组安心待场中绝不抢线！",
            instruction: role =>
            {
                var idx = Array.IndexOf(prioritySeats, role);
                return idx switch
                {
                    5 => $"推导：{Seat(role)}【锁链1】→ 先拉①号吃满第3枪解土，立刻回场中交给禁1！",
                    1 => $"推导：{Seat(role)}【锁链2】→ 拉②号吃满解土，立刻回场中交给禁2！",
                    7 => $"推导：{Seat(role)}【锁链3】→ 全程拉住③号连吃3枪解完土再回中！",
                    6 => $"推导：{Seat(role)}【禁止1】→ 等锁1解完土立刻接手①号拉外侧！",
                    2 => $"推导：{Seat(role)}【禁止2】→ 等锁2解完土立刻接手②号拉外侧！",
                    _ => $"推导：{Seat(role)}【{MarkNameOf(role)}】→ 你已解完土，站场中避开干扰黑洞别碰外线！",
                };
            },
            callouts: LiveBlackHoleCallouts,
            principle: "中土组（锁1/2/3）在此波全部解土，长土组（禁1/2）在此波先吃前1~2枪，为第4波收尾做好铺垫。");

        var isLongBh = bhState.ImplosionAttack == ActionId.LongitudinalImplosion;
        var slap3Left = bhState.SlapAttacks[2] == ActionId.SlapHappy_Left;
        ExplainP3(
            bh + 109.0f, 15.0f,
            "白洞(满血!) + 聚爆 + 响亮亮耳光 3",
            watchGuide: new TeachingWatchGuide(
                "①盯血条(白洞不满100%石化!) ②看卡奥斯经/纬聚爆 ③转视角看巨型凯夫卡举哪只手",
                "群抬满血吃白洞 → 经先左右/纬先前后 → 进耳光安全侧(右手8人摊 / 左手THD三散)",
                WatchAnchorKind.SelfStatus, AnchorTag: "盯满血吃白洞 + 聚爆 + 凯夫卡举手"),
            watchFor: $"连续三招：①艾克斯迪斯【白洞】（不满100%血石化、<50%秒杀）；②卡奥斯【{(isLongBh ? "经度聚爆(先前后后左右)" : "纬度聚爆(先左右后前后)")}】；③巨型凯夫卡【耳光3】！",
            rule: $"先靠拢抬满100%血吃白洞，再躲两刀聚爆，紧接着进耳光安全半场【{(slap3Left ? "8人抱团分摊" : "T/H/D三向分散")}】！",
            instruction: role => $"推导：①{(IsHealer(role) ? "奶妈立刻群抬把全团奶到100%满血吃白洞！" : "靠拢吃满100%血防白洞石化！")} ②聚爆先躲{(isLongBh ? "左右→再穿前后" : "前后→再穿左右")}；③顺势进耳光安全侧【{(slap3Left ? "8人抱团分摊" : "按T/H/D三向分散")}】！",
            actionBadge: role => IsHealer(role) ? "[满血] 白洞！立刻将全团奶至 100% 满血！" : "[满血] 靠拢吃满 100% 血防白洞石化！",
            principle: "【白洞】检测全团当前血量：100%无事，50%~99%石化，低于50%直接秒杀！吃完白洞立刻接聚爆+耳光，节奏极紧。");

        ExplainP3(
            bh + 124.0f, 15.0f,
            "黑洞第4波（禁1/禁2收尾）+ 趴桌分边",
            watchGuide: new TeachingWatchGuide(
                "看最后1波①②号黑洞 + 场边巨型凯夫卡传送趴桌方向",
                "禁1拉①解土回中；凯夫卡趴桌打场中直线时：禁2单带线去一侧，其余7人去对面侧",
                WatchAnchorKind.WorldPoint,
                DynamicWorldAnchor: _ => state.Objects.Kefka is { } k ? k.Position + new Vector3(0f, 5.5f, 0f) : null,
                AnchorTag: "看场边凯夫卡趴桌方向"),
            watchFor: "最后1波黑洞：禁1拉①号、禁2拉②号；禁1解完土回中后，禁2改接①号，紧接着巨型凯夫卡趴桌打场中直线！",
            rule: "凯夫卡趴桌打场中直线时：【禁2】独自把线带到一侧场边，其余7人大团去对面侧边躲直线！",
            instruction: role =>
            {
                var idx = Array.IndexOf(prioritySeats, role);
                return idx switch
                {
                    6 => $"推导：{Seat(role)}【禁止1】→ 拉①号解完土立刻回场中，随后跟7人大团去禁2对面侧躲凯夫卡趴桌直线！",
                    2 => $"推导：{Seat(role)}【禁止2】→ 先拉②号再改接①号，凯夫卡趴桌时你独自把线带去高亮侧边场边解完最后1枪土！",
                    _ => $"推导：{Seat(role)}【{MarkNameOf(role)}】→ 凯夫卡趴桌时跟7人大团去【禁2的对面侧边】躲中路大直线！",
                };
            },
            callouts: LiveBlackHoleCallouts,
            principle: "黑洞收尾波！如果禁2把黑洞线带进大团侧边会直接扫死全队，所以禁2单去一侧、其余7人去对面躲趴桌直线。");

        var supStackFirst = !bhState.StackTargets[0].IsDps();
        ExplainP3(
            bh + 139.0f, 10.8f,
            "收尾踩塔 · 冰封两轮黄圈（NoCCHH）",
            watchGuide: new TeachingWatchGuide(
                "以第4波凯夫卡为12点放两轮黄圈，同时看卡奥斯第1轮分摊点 TN 还是 DPS",
                "口诀【NoCCHH】：1黄圈全员放场中 → 2黄圈 TN去相对12点 / DPS去相对6点",
                WatchAnchorKind.ArenaEdge, AnchorTag: "以凯夫卡为12点放2轮黄圈"),
            watchFor: $"以凯夫卡为12点，脚下连放2轮【冰封】黄圈！同时卡奥斯点名【{(supStackFirst ? "TN组" : "DPS组")}】先吃场中4人分摊！",
            rule: "口诀【NoCCHH】：全员先在【场中】放第1个黄圈，一炸立刻散开——【TN去相对12点、DPS去相对6点】放第2个黄圈！",
            instruction: role =>
            {
                var isDps = IsDps(role);
                var youStack1 = isDps != supStackFirst;
                var westPair = role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;
                return $"推导：{Seat(role)}先在【场中】放第1黄圈 → 立刻去【{(isDps ? "相对6点" : "相对12点")}】放第2黄圈 → 下一步你是【{(youStack1 ? "回场中4人分摊" : westPair ? "踩左侧双人塔" : "踩右侧双人塔")}】！";
            },
            destinationLabel: role => IsDps(role) ? "2黄圈(相对6点)" : "2黄圈(相对12点)",
            principle: "两轮黄圈如果乱放会把双脚塔或场中分摊位全堵死；按NoCCHH统一先中、再分南北放圈，就能把左右两座双人塔和场中空间全部让干净！");

        ExplainP3(
            bh + 149.8f, 8.2f,
            "轰隆隆跺脚 · 踩塔与分摊互换（左先右后）",
            watchGuide: new TeachingWatchGuide(
                "看凯夫卡双脚西/东两座塔，核对卡奥斯第1轮分摊点了自己组还是对面组",
                "MT/H1/D1/D3左塔(先换)、ST/H2/D2/D4右塔(后换)；被点先分摊再换塔，未点先塔再分摊",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看西/东双脚塔与分摊点名"),
            watchFor: "凯夫卡双脚处出现西/东双人塔，卡奥斯连续点名2次4人分摊【轰击】！",
            rule: "以末轮凯夫卡为12点，固定【MT/H1/D1/D3 管左塔，ST/H2/D2/D4 管右塔】——左塔先炸先换人、右塔后炸后换人！",
            instruction: role =>
            {
                var isDps = IsDps(role);
                var youStack1 = isDps != supStackFirst;
                var westPair = role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;
                var towerSide = westPair ? "左塔(先换)" : "右塔(后换)";
                return youStack1
                    ? $"推导：本轮先点你们组吃分摊→ {Seat(role)}先在【场中4人分摊】，炸完立刻换去踩【{towerSide}】！"
                    : $"推导：本轮先点对面组吃分摊→ {Seat(role)}先去踩【{towerSide}】，踩完立刻回【场中4人分摊】！";
            },
            destinationLabel: role => (IsDps(role) != supStackFirst) ? "先分摊→换踩塔" : "先踩塔→换分摊",
            callouts: _ =>
            [
                new TeachingCallout(bhState.KefkaPosition[4].Apply(new Vector3(-10f, 0f, 0f)), "左塔(先换)", ColorGold, 1.5f, IsAnswer: false),
                new TeachingCallout(bhState.KefkaPosition[4].Apply(new Vector3(10f, 0f, 0f)), "右塔(后换)", ColorCyan, 1.5f, IsAnswer: false),
            ],
            alternateNote: role => (IsDps(role) != supStackFirst)
                ? "换点名：若先点对面组吃分摊，则改为【先踩本侧双人塔 → 踩完回场中吃第2轮4人分摊】。"
                : "换点名：若先点你们组吃分摊，则改为【先场中4人分摊 → 炸完立刻换去踩本侧双人塔】。",
            principle: "两座双人塔和两轮4人分摊错峰判定：每座塔需要恰好2人，分摊需要4人，必须按“左塔先换、右塔后换”准时完成交接。",
            visuals: (_, _, _) =>
            [
                new TeachingVisual.Circle(bhState.KefkaPosition[4].Apply(new Vector3(-10f, 0f, 0f)), 3.2f, FillAmber, BorderAmber, "左塔(先换)"),
                new TeachingVisual.Circle(bhState.KefkaPosition[4].Apply(new Vector3(10f, 0f, 0f)), 3.2f, FillCyan, BorderCyan, "右塔(后换)"),
            ]);

        ExplainP3(
            bh + 158.0f, 8.0f,
            "P3 收尾 · 大爆炸远离 + 强化冰封保持移动！",
            watchGuide: new TeachingWatchGuide(
                "看场中大爆炸落点 + 艾克斯迪斯读条【强化冰封】结束瞬间！",
                "远离场中大爆炸并保持持续走动别停（停步立即冻结！），随后先后击杀双神进P4",
                WatchAnchorKind.Boss, AnchorTag: "看【强化冰封】读条保持移动"),
            watchFor: "场中炸出【大爆炸】圆圈，同时【强化冰封】读条结算——结算瞬间必须保持移动！",
            rule: "立刻远离场中大爆炸，并在强化冰封判定前后一直走动别停！随后先后击杀双神进入 P4！",
            instruction: role => $"{Seat(role)}：立刻远离场中大爆炸圆圈，并且【持续走动不要停】直到强化冰封判定过去！",
            actionBadge: _ => "[冰封] 远离场中并一直走动！停步会被冻结！",
            principle: "【强化冰封】在判定瞬间检测玩家是否移动：静止不动会被直接冻结+伤害降低；躲完这招即可全力收掉双神转场 P4！");
    }

    private static void ExplainSlap(
        MechanicTeaching t,
        float timeShift,
        float endFightTime,
        UmadP3FullState state,
        float from,
        float duration,
        string title,
        bool isLeftSafeStack)
    {
        ExplainShifted(
            t, timeShift, endFightTime,
            from, duration,
            $"二运 · {title}（{(isLeftSafeStack ? "8人抱团分摊" : "T/H/D 三向分散")}）",
            watchGuide: new TeachingWatchGuide(
                "转视角看场边巨型凯夫卡举起哪只手！（不看手无法分辨分摊还是分散）",
                "举右手打左侧 → 去右侧8人抱团分摊 ｜ 举左手打右侧 → 去左侧 T/H/D 三向分散",
                WatchAnchorKind.WorldPoint,
                DynamicWorldAnchor: _ => state.Objects.Kefka is { } k ? k.Position + new Vector3(0f, 6.5f, 0f) : null,
                AnchorTag: "看场边巨型凯夫卡举哪只手"),
            watchFor: "巨型凯夫卡传送到场边读条【响亮亮耳光】！看他举哪只手：【举右手打左侧 → 去右安全8人分摊；举左手打右侧 → 去左安全三向分散】。",
            rule: isLeftSafeStack
                ? "本把举右手打左侧 → 去安全侧(右)8人紧贴抱团分摊！"
                : "本把举左手打右侧 → 去安全侧(左)按 T / H / D 三个扇形方向分散（同职能抱团、不同职能别重叠）！",
            instruction: role => isLeftSafeStack
                ? $"推导：凯夫卡举右手打左侧→ {Seat(role)}立刻跑去安全侧【8人紧贴抱团分摊】！"
                : $"推导：凯夫卡举左手打右侧→ {Seat(role)}立刻跑去安全侧【{(IsTank(role) ? "T专属扇形" : IsHealer(role) ? "奶专属扇形" : "DPS专属扇形")}】分散！",
            alternateNote: _ => isLeftSafeStack
                ? "换举手：若凯夫卡举左手打右侧，安全半场变为左侧，且改为 T / H / D 三向扇形分散（绝不可8人抱团）。"
                : "换举手：若凯夫卡举右手打左侧，安全半场变为右侧，且改为全员8人抱团分摊。",
            principle: "巨型凯夫卡的一巴掌既劈半场又绑定附加判定：右手=右侧安全+8人分摊，左手=左侧安全+T/H/D三向分散，切忌记混！");
    }

    // ===================== PHASE 4 LIVE LESSONS =====================

    internal static void AttachP4(UmadP4FullState state, SimWorld world, float timeShift = 0f, float endFightTime = float.MaxValue)
    {
        var t = world.Teaching;
        t.SetOverview(OverviewForStage(4));

        const float ks0 = UmadP4FullScenario.PreKefkaSaysOffsetSec;
        var ks = state.KefkaSays;

        void ExplainP4(
            float fromFightTime,
            float duration,
            string title,
            string watchFor,
            string rule,
            Func<PartyRole, string> instruction,
            Func<PartyRole, Vector3?>? destination = null,
            Func<PartyRole, string?>? destinationLabel = null,
            Func<PartyRole, TeachingFacing?>? facing = null,
            Func<PartyRole, string?>? actionBadge = null,
            Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
            float quizRevealSeconds = 2.4f,
            Func<PartyRole, string?>? alternateNote = null,
            string principle = "",
            Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
            TeachingWatchGuide? watchGuide = null)
            => ExplainShifted(t, timeShift, endFightTime, fromFightTime, duration, title, watchFor, rule, instruction,
                destination, destinationLabel, facing, actionBadge, callouts, quizRevealSeconds, alternateNote,
                principle, visuals, watchGuide: watchGuide);

        string MysterySummary(MysteryCast m)
            => $"冰={(m.Blizzard == KefkaCast.BlizzardReal ? "蓝真(躲)" : "红假(踩!)")} / 雷={(m.Lightning == KefkaCast.LightningReal ? "蓝真(躲)" : "红假(踩!)")}";

        // Mystery 1 + Grand Cross 1
        ExplainP4(
            ks0 + 1.4f, 15.0f,
            "P4 · 玄乎乎魔法 1 + 大十字 1",
            watchGuide: new TeachingWatchGuide(
                "躲凯夫卡冰雷(蓝真/红假)的同时，扫视东北场外新生艾克斯迪斯【大十字1】有无红问号！",
                "冰雷蓝真躲/红假踩；记下大十字1真假(有问号则这一批水雷/石化眼/炸弹全部反转)",
                WatchAnchorKind.WorldPoint, WorldAnchor: P4NeoExdeathAnchor, AnchorTag: "看东北场外新生艾克斯迪斯(大十字1)"),
            watchFor: $"①凯夫卡第1波冰雷：{MysterySummary(ks.Mystery[0])}；②右上新生艾克斯迪斯【大十字1】={(ks.Wave1True ? "无问号=真" : "有红问号=假→赋予效果全部反转！")}。",
            rule: "先找冰扇形和雷直线的安全交集。记下大十字1的真假，水雷按长短结算。",
            instruction: role => $"推导：第1波冰雷【{MysterySummary(ks.Mystery[0])}】→ {Seat(role)}站进交集安全格！记住【大十字1 = {(ks.Wave1True ? "真" : "假")}】。",
            principle: "P4核心规则【问号反转】：BOSS读条带红问号则效果反转！开场连躲3波冰雷的同时记录大十字与卡奥斯的真假。");

        // Chaos 1 + Mystery 2 + Grand Cross 2
        var c0 = ks.ChaosMysteries[0];
        var c0Name = c0.Cast == ChaosCast.Inferno ? "混沌之炎(火)" : "混沌之水(水)";
        var c0Res = c0.SolutionIsChariot ? "钢铁(离开放置点)" : "月环(场中抱团)";
        ExplainP4(
            ks0 + 16.4f, 15.0f,
            "P4 · 卡奥斯第1存魔 + 玄乎乎魔法 2 + 大十字 2",
            watchGuide: new TeachingWatchGuide(
                "扫视西北场外卡奥斯存火/水有无红问号 + 东北大十字2有无红问号 + 脚冰雷",
                "卡奥斯火真=钢铁/假=月环，水真=月环/假=钢铁；冰雷蓝真躲/红假踩，记大十字2真假",
                WatchAnchorKind.WorldPoint, WorldAnchor: P4ChaosAnchor, AnchorTag: "看西北场外卡奥斯(第1存魔)"),
            watchFor: $"①卡奥斯【{c0Name}】={(c0.IsTrue ? "真" : "假")} → 稍后变成【{c0Res}】；②第2波冰雷：{MysterySummary(ks.Mystery[1])}；③【大十字2】={(ks.Wave2True ? "真" : "假")}。",
            rule: "站进第2波冰雷安全格，记住卡奥斯存下的结果（火真=钢铁/假=月环；水真=月环/假=钢铁）。",
            instruction: role => $"推导：第2波冰雷【{MysterySummary(ks.Mystery[1])}】→ {Seat(role)}进安全格！记住卡奥斯【{c0Name}】最终是【{c0Res}】、大十字2=【{(ks.Wave2True ? "真" : "假")}】。",
            principle: "卡奥斯读条时会把火/水先存起来稍后引爆：火原本是钢铁(带问号变月环)，水原本是月环(带问号变钢铁)。");

        // Chaos 2 + Mystery 3 + Grand Cross 3
        var c1 = ks.ChaosMysteries[1];
        var c1Name = c1.Cast == ChaosCast.Inferno ? "混沌之炎(火)" : "混沌之水(水)";
        var c1Res = c1.SolutionIsChariot ? "钢铁(离开放置点)" : "月环(场中抱团)";
        ExplainP4(
            ks0 + 31.4f, 17.5f,
            "P4 · 卡奥斯第2存魔 + 玄乎乎魔法 3 + 大十字 3",
            watchGuide: new TeachingWatchGuide(
                "扫视西北场外卡奥斯第2存魔有无问号 + 躲第3波冰雷，准备看状态栏黑白伤！",
                "火真钢/假月、水真月/假钢；第3波冰雷结束立刻切入【无之泛滥(鸳鸯锅)】",
                WatchAnchorKind.WorldPoint, WorldAnchor: P4ChaosAnchor, AnchorTag: "看西北场外卡奥斯(第2存魔)"),
            watchFor: $"①卡奥斯【{c1Name}】={(c1.IsTrue ? "真" : "假")} → 稍后变成【{c1Res}】；②第3波冰雷：{MysterySummary(ks.Mystery[2])}；③大十字3即将赋予【黑白伤 + 超越死亡/亚拉戈】！",
            rule: "躲完第3波冰雷立刻看自己状态栏黑白伤与生死DEBUFF，准备进【无之泛滥(鸳鸯锅)】！",
            instruction: role => $"推导：第3波冰雷【{MysterySummary(ks.Mystery[2])}】→ {Seat(role)}站安全格！记住卡奥斯【{c1Name}】最终是【{c1Res}】，马上准备看鸳鸯锅！",
            principle: "第3波冰雷一结束就会立刻切入P4最核心机制【无之泛滥(鸳鸯锅)】。");

        // Flood of Naught (Yin-Yang Pot)
        var leftIsWhite = ks.Antilights[0].Antilight == Antilight.White;
        ExplainP4(
            ks0 + 48.9f, 14.3f,
            "P4 · 无之泛滥（鸳鸯锅 · 严禁跨中线！）",
            watchGuide: new TeachingWatchGuide(
                "①看状态栏(白伤/黑伤 + 超越死亡/亚拉戈) ②只看【无之泛滥】读条有无红问号！",
                "无问号(真)：超越死亡吃同色、亚拉戈吃异色 ｜ 有问号(假)：光色取反！严禁跨中线2m即死线",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏黑白伤 + 无之泛滥有无问号"),
            watchFor: $"①看自己状态栏：【生者之伤(白)/死者之伤(黑)】+【超越死亡/亚拉戈领域】；②只看【无之泛滥】读条：本把={(ks.Wave4True ? "无问号(真→按地面光色站)" : "有红问号(假→左右黑白光实际颜色反转！)")}！",
            rule: "极简神口诀：不用看大十字3真假，只看无之泛滥！真→【超越死亡吃同色、亚拉戈吃异色】；假→反过来！严禁碰中线2m即死直线【生死之境】！",
            instruction: role =>
            {
                var idx = Array.IndexOf(ks.Wave3.List, role);
                if (idx < 0) return $"{Seat(role)}：站进对应半场，严禁跨越中线！";
                var hasBeyondDeath = idx % 2 == 0;
                var hasWhiteWound = ks.Wounds[idx];
                var standInLeft = (idx % 2 == 0) ^ hasWhiteWound ^ leftIsWhite;
                var targetColor = (standInLeft == leftIsWhite) ? "实际白光半场" : "实际黑光半场";
                var woundText = hasWhiteWound ? "生者之伤(白)" : "死者之伤(黑)";
                var debuffText = hasBeyondDeath
                    ? ks.Wave3True ? "超越死亡(致命伤锁1血)" : "超越死亡(避免致命伤)"
                    : ks.Wave3True ? "亚拉戈领域(少受伤)" : "亚拉戈领域(吃66000伤害)";
                return $"推导：{Seat(role)}是【{woundText} + {debuffText}】，结合无之泛滥{(ks.Wave4True ? "真" : "假(反转)")} → 去站【{targetColor}】对应半场！严禁跨中线！";
            },
            destinationLabel: role =>
            {
                var idx = Array.IndexOf(ks.Wave3.List, role);
                if (idx < 0) return "鸳鸯锅安全半场";
                var standInLeft = (idx % 2 == 0) ^ ks.Wounds[idx] ^ leftIsWhite;
                return (standInLeft == leftIsWhite) ? "站实际白光半场" : "站实际黑光半场";
            },
            actionBadge: _ => "[警] 严禁踩中间2m即死直线【生死之境】！",
            callouts: _ =>
            [
                new TeachingCallout(ks.NeoExdeathDirection.Apply(new Vector3(-8f, 0f, 0f)), leftIsWhite ? "[白] 实际白光半场" : "[黑] 实际黑光半场", leftIsWhite ? ColorGold : ColorViolet, 1.6f, IsAnswer: false),
                new TeachingCallout(ks.NeoExdeathDirection.Apply(new Vector3(8f, 0f, 0f)), leftIsWhite ? "[黑] 实际黑光半场" : "[白] 实际白光半场", leftIsWhite ? ColorViolet : ColorGold, 1.6f, IsAnswer: false),
            ],
            alternateNote: _ => "换点名：只看无之泛滥显示。无问号时超越死亡选同色，领域选异色；有问号时反过来。",
            principle: "大十字3真时超越死亡锁1血、领域反伤为受伤×10。假时超越死亡避开致命伤、领域反伤为(66999−受伤)×10，最低为0。中间2m【生死之境】碰线直接秒杀。",
            visuals: (_, _, _) =>
            {
                var lineOrigin = ks.NeoExdeathDirection.Apply(new Placement(new Vector3(0f, 0f, -20f), 0f));
                return
                [
                    new TeachingVisual.Rect(lineOrigin.Position, lineOrigin.Rotation, 40f, 1.1f, FillDanger, BorderDanger, "即死中线 · 严禁跨越!"),
                ];
            });

        // Elements Wave 1 + Accel Bomb 1
        string SecondElementSpot(PartyRole role)
        {
            var idx = Array.IndexOf(ks.ElemRoles[1].List, role);
            var solo = idx % 4 == (ks.ElemTrue[1] ? 2 : 3);
            return IsDps(role) ? solo ? "D单人" : "C分摊" : solo ? "B单人" : "A分摊";
        }

        var e1True = ks.ElemTrue[0];
        ExplainP4(
            ks0 + 63.2f, 8.8f,
            "P4 · 第1轮水雷（ABCD）+ 加速度炸弹",
            watchGuide: new TeachingWatchGuide(
                "看状态栏短倒计时水/雷与头上【加速度炸弹】，结合对应大十字真假判断！",
                "TN分摊12(A)/单人3(B)，DPS分摊6(C)/单人9(D)(假则水雷互换)；炸弹真停手、假移动",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏水/雷与加速度炸弹"),
            watchFor: $"短水雷（大十字{(ks.Wave1First ? "1·51秒" : "2·36秒")}）即将结算（本轮大十字={(e1True ? "真：水=3人分摊 / 雷=单人钢铁" : "假：水雷反转！水=单人钢铁 / 雷=3人分摊！")}）；同时看头上有没有【加速度炸弹】！",
            rule: "鸟野固定ABCD：【TN 3人分摊去12点(A) / 单人去3点(B)；DPS 3人分摊去6点(C) / 单人去9点(D)】；炸弹【真停手、假移动】！",
            instruction: role =>
            {
                var idx = Array.IndexOf(ks.ElemRoles[0].List, role);
                var isSolo = idx >= 0 && (e1True ? idx % 4 == 2 : idx % 4 == 3);
                var isDps = IsDps(role);
                var spot = isSolo ? (isDps ? "9点(D)单人钢铁" : "3点(B)单人钢铁") : (isDps ? "6点(C)3人分摊" : "12点(A)3人分摊");
                var bomb = ks.BombFor(role);
                var bombText = bomb is { } b && b.ResolveKs < 80f
                    ? (b.IsTrue ? " ＋ [警]你是【真加速度炸弹】：结算前彻底停手别动！" : " ＋ [警]你是【假加速度炸弹】：结算时务必保持走动！")
                    : "";
                return $"推导：本轮大十字{(e1True ? "真" : "假")} → {Seat(role)}去【{spot}】！{bombText}";
            },
            destinationLabel: role =>
            {
                var idx = Array.IndexOf(ks.ElemRoles[0].List, role);
                var isSolo = idx >= 0 && (e1True ? idx % 4 == 2 : idx % 4 == 3);
                return isSolo ? (IsDps(role) ? "9点(D)单人" : "3点(B)单人") : (IsDps(role) ? "6点(C)3人分摊" : "12点(A)3人分摊");
            },
            actionBadge: role =>
            {
                var bomb = ks.BombFor(role);
                if (bomb is not { } b || b.ResolveKs >= 80f) return null;
                return b.IsTrue ? "[停手] 真加速度炸弹！倒计时结束前彻底停手别动！" : "[疾跑] 假加速度炸弹！倒计时结束时保持移动！";
            },
            alternateNote: _ => "记住口诀：TN 12(分摊)/3(单人)、DPS 6(分摊)/9(单人)，大十字假则水雷属性互换；炸弹真停手、假移动！",
            principle: "水原本是8m分摊、雷原本是8m单人钢铁，大十字带问号则两者反转！加速度炸弹判定时：真炸弹动/普攻/读条直接炸死，假炸弹不动直接炸死！");

        // Gaze Wave 1 + Mana Charge Thunder
        var w1GazeTrue = ks.Wave1True;
        ExplainP4(
            ks0 + 72.0f, 9.0f,
            $"P4 · 第1轮石化眼（{(w1GazeTrue ? "真眼：面向BOSS" : "假眼：互看")}）+ 存储暴雷",
            watchGuide: new TeachingWatchGuide(
                "①看自己头顶有无石化眼 + 回忆大十字1真假 ②瞄一眼凯夫卡【存储暴雷】蓝真/红假",
                "人前人后：真眼=2眼站后面向BOSS、人群站前背对 ｜ 假眼=2眼站前左右互看、人群站后面向双眼",
                WatchAnchorKind.SelfStatus, AnchorTag: "看头顶石化眼 + 存储暴雷真假"),
            watchFor: $"①凯夫卡读条【存储暴雷】；②2人头顶亮石化眼——本轮大十字为【{(w1GazeTrue ? "真眼(两眼面向BOSS，人群背对双眼)" : "假眼(两眼互看、人群面向双眼)")}】！",
            rule: "鸟野【人前人后】：真眼=2眼站后方面向BOSS、6人群站前方背对；假眼=2眼站前方左右互看、6人站后方面向双眼！",
            instruction: role =>
            {
                var isEye = role == ks.Wave1[0] || role == ks.Wave1[4];
                if (isEye)
                    return w1GazeTrue
                        ? $"推导：{Seat(role)}是【真石化眼】→ 站后方眼位，结算前【面向BOSS，避免与另一只眼对视】！"
                        : $"推导：{Seat(role)}是【假石化眼】→ 站前方左右眼位，结算前【面对另一只眼互看】！";
                return GazeCrowdInstruction(role, w1GazeTrue);
            },
            facing: role => BuildP4GazeFacing(world, ks.Wave1, ks.Mystery[3], w1GazeTrue, role, useBasis: true),
            actionBadge: role =>
            {
                var isEye = role == ks.Wave1[0] || role == ks.Wave1[4];
                if (isEye) return w1GazeTrue ? "[眼] 你是真眼！站后方面向BOSS！" : "[眼] 你是假眼！站前方与另一只眼面对互看！";
                return GazeCrowdBadge(w1GazeTrue);
            },
            alternateNote: _ => w1GazeTrue
                ? "换真假：若本轮大十字为【假眼】，2只眼改站前方左右面对互看，6人改站后方面向双眼！"
                : "换真假：若本轮大十字为【真眼】，2只眼改站后方面向BOSS，6人群改站前方背对双眼！",
            principle: "真眼会石化看向它的人，假眼会石化没看向它的人。两眼分别判定，假眼时人群必须同时面向两眼。");

        // Ultima + Stray Flames
        ExplainP4(
            ks0 + 81.0f, 11.4f,
            $"P4 · 究极AOE + 混沌之炎（{(ks.InfernoMystery.SolutionIsChariot ? "钢铁直去水雷位" : "月环场中抱团")}）",
            watchGuide: new TeachingWatchGuide(
                "吃完究极AOE，回忆前半西北卡奥斯【混沌之炎(火)】有没有红问号！",
                "火真(无问号) = 场中放钢铁后直去第二轮水雷位 ｜ 火假(有问号) = 月环(全员场中抱团)",
                WatchAnchorKind.SelfStatus, AnchorTag: "回忆卡奥斯存火(钢铁/月环)"),
            watchFor: $"先吃全屏AOE【究极】，紧接着结算前面存下的卡奥斯【混沌之炎】！",
            rule: "前面卡奥斯存火为真=场中放钢铁，圈出现后直接去第二轮水雷位；存火为假=月环(全员紧贴场中安全圆抱团)。",
            instruction: role => ks.InfernoMystery.SolutionIsChariot
                ? $"推导：前面卡奥斯火最终是【钢铁(远离)】→ {Seat(role)}场中放火，钢铁出现后直接去{SecondElementSpot(role)}，按冰安全侧微调！"
                : $"推导：前面卡奥斯火最终是【月环(靠内)】→ {Seat(role)}场中抱团等月环判定后去{SecondElementSpot(role)}！",
            destinationLabel: _ => ks.InfernoMystery.SolutionIsChariot ? "放钢铁后直去水雷位" : "混沌之炎(月环场中)",
            principle: "卡奥斯存下的【混沌之炎】在此引爆：火真=6m钢铁(须远离)、火假=6m内安全月环(须贴场中)。");

        // Elements Wave 2 + Accel Bomb 2
        var e2True = ks.ElemTrue[1];
        ExplainP4(
            ks0 + 92.4f, 5.1f,
            "P4 · 第2轮水雷（冰封微偏）+ 加速度炸弹",
            watchGuide: new TeachingWatchGuide(
                "①看凯夫卡【存储冰封】真假 ②看状态栏第2轮水/雷与加速度炸弹 + 回忆大十字真假",
                "照旧 TN 12/3、DPS 6/9 并按冰安全侧微偏一步；炸弹真停手、假移动",
                WatchAnchorKind.SelfStatus, AnchorTag: "看2轮水雷/炸弹 + 存储冰封"),
            watchFor: $"①凯夫卡【存储冰封】同时炸长水雷（大十字{(ks.Wave1First ? "2·61秒" : "1·76秒")}）（本轮大十字={(e2True ? "真：水分摊/雷单人" : "假：水单人/雷分摊！")}）；②检查第2轮加速度炸弹！",
            rule: "照旧【TN 12(分摊)/3(单人)、DPS 6(分摊)/9(单人)】并按冰安全侧微偏一步；炸弹【真停手、假移动】！",
            instruction: role =>
            {
                var idx = Array.IndexOf(ks.ElemRoles[1].List, role);
                var isSolo = idx >= 0 && (e2True ? idx % 4 == 2 : idx % 4 == 3);
                var isDps = IsDps(role);
                var spot = isSolo ? (isDps ? "9点(D)单人钢铁" : "3点(B)单人钢铁") : (isDps ? "6点(C)3人分摊" : "12点(A)3人分摊");
                var bomb = ks.BombFor(role);
                var bombText = bomb is { } b && b.ResolveKs >= 80f
                    ? (b.IsTrue ? " ＋ [警]你是【真加速度炸弹】：结算前停手别动！" : " ＋ [警]你是【假加速度炸弹】：结算时保持走动！")
                    : "";
                return $"推导：第2轮大十字{(e2True ? "真" : "假")} → {Seat(role)}去【{spot}】微偏安全位！{bombText}";
            },
            actionBadge: role =>
            {
                var bomb = ks.BombFor(role);
                if (bomb is not { } b || b.ResolveKs < 80f) return null;
                return b.IsTrue ? "[停手] 真加速度炸弹！倒计时结束前彻底停手别动！" : "[疾跑] 假加速度炸弹！倒计时结束时保持移动！";
            },
            principle: "长倒计时的第2轮水雷与加速度炸弹在此同时结算，走位规则与第1轮ABCD完全一致。");

        // Gaze Wave 2
        var w2GazeTrue = ks.Wave2True;
        ExplainP4(
            ks0 + 97.5f, 7.5f,
            $"P4 · 第2轮石化眼（{(w2GazeTrue ? "真眼：面向BOSS" : "假眼：互看")}）",
            watchGuide: new TeachingWatchGuide(
                "看自己头顶有无第2轮石化眼，结合大十字2真假判断面向BOSS还是互看！",
                "真眼=2眼南侧面向BOSS、人群北侧背对 ｜ 假眼=2眼场中左右互看、人群南侧面向双眼",
                WatchAnchorKind.SelfStatus, AnchorTag: "看第2轮石化眼 + 大十字2真假"),
            watchFor: $"第2轮2人石化眼结算——本轮大十字为【{(w2GazeTrue ? "真眼(两眼面向BOSS，人群背对双眼)" : "假眼(两眼互看、人群面向双眼)")}】！",
            rule: "同样按鸟野【人前人后】：真眼在南(后)面向BOSS、人群在北(前)背对；假眼在场中左右互看、人群在南(后)面向双眼！",
            instruction: role =>
            {
                var isEye = role == ks.Wave2[0] || role == ks.Wave2[4];
                if (isEye)
                    return w2GazeTrue
                        ? $"推导：{Seat(role)}是第2轮【真石化眼】→ 站南侧眼位，结算前【面向BOSS，避免与另一只眼对视】！"
                        : $"推导：{Seat(role)}是第2轮【假石化眼】→ 站场中左右眼位，结算前【面对另一只眼互看】！";
                return GazeCrowdInstruction(role, w2GazeTrue);
            },
            facing: role => BuildP4GazeFacing(world, ks.Wave2, ks.Mystery[3], w2GazeTrue, role, useBasis: false),
            actionBadge: role =>
            {
                var isEye = role == ks.Wave2[0] || role == ks.Wave2[4];
                if (isEye) return w2GazeTrue ? "[眼] 你是真眼！面向BOSS，避免与另一只眼对视！" : "[眼] 你是假眼！与另一只眼面对互看！";
                return GazeCrowdBadge(w2GazeTrue);
            },
            alternateNote: _ => w2GazeTrue
                ? "换真假：若本轮为【假眼】，2眼站场中左右互看，人群站南侧面向双眼！"
                : "换真假：若本轮为【真眼】，2眼站南侧面向BOSS，人群站北侧背对！",
            principle: "以第2轮大十字为准。真眼时人群背对双眼，假眼时两眼互看、人群面向双眼。");

        // Mana Release + Stray Spray
        ExplainP4(
            ks0 + 105.0f, 11.5f,
            $"P4 · 魔法放出（冰+雷）+ 混沌之水（{(ks.TsunamiMystery.SolutionIsChariot ? "钢铁靠外" : "月环靠内")}）",
            watchGuide: new TeachingWatchGuide(
                "看凯夫卡【魔法放出】冰/雷蓝红球（存储×放出：同真同假=真、一真一假=假）+ 回忆存水结果",
                "水真(月环)站内圈、水假(钢铁)站外圈；在对应内外圈选冰+雷交集安全格",
                WatchAnchorKind.Boss, AnchorTag: "看魔法放出真假球 + 回忆存水"),
            watchFor: "同时结算前面存下的【混沌之水】+ 凯夫卡【魔法放出】冰与雷（存储×放出：同真/同假=真、一真一假=假）！",
            rule: "混沌之水真=月环(靠内安全格)、水假=钢铁(靠外安全格)，直接站进内/外对应的冰雷安全交集格一举躲三招！",
            instruction: role => $"推导：前面混沌之水最终是【{(ks.TsunamiMystery.SolutionIsChariot ? "钢铁→站外圈" : "月环→站内圈")}】+ 冰雷魔法放出 → {Seat(role)}找水、冰、雷三者安全区的交集！",
            destinationLabel: _ => ks.TsunamiMystery.SolutionIsChariot ? "外圈冰雷安全格" : "内圈冰雷安全格",
            principle: "卡奥斯存下的水与凯夫卡存下的冰/雷同时引爆；先定内外（水月环在内、水钢铁在外），再在冰雷安全格里落脚。");

        // P4 Burn
        ExplainP4(
            ks0 + 116.5f, 16.0f,
            "P4 收尾 · 压血进 P5（< 25%）",
            watchGuide: new TeachingWatchGuide(
                "看最后全屏AOE「究极」与凯夫卡剩余血量条",
                "回中吃群减抬血，压至 25% 以下转场进入最终阶段 P5",
                WatchAnchorKind.Boss, AnchorTag: "看BOSS血条(<25%进P5)"),
            watchFor: "最后一次全屏AOE【究极】，随后检测 BOSS 血量是否低于 25%！",
            rule: "全员回中吃群减群抬，全力输出把血量压至 25% 以下，进入最终阶段 P5（魔法少女凯夫卡）！",
            instruction: role => $"{Seat(role)}：回中吃满最后一次【究极】奶与减伤，全力输出压至 25% 以下进入 P5！",
            principle: "P4全部机制结束，只要血量压低至25%以下即可开启最终决战 P5。");
    }

    private static string GazeCrowdInstruction(PartyRole role, bool isTrue) => isTrue
        ? $"{Seat(role)}站前方集合位，背对两只石化眼。"
        : $"{Seat(role)}站后方集合位，面向双眼中间，让两只眼都在正面。";

    private static string GazeCrowdBadge(bool isTrue) =>
        isTrue ? "[眼] 人群背对双眼" : "[眼] 人群面向双眼中间";

    private static TeachingFacing BuildP4GazeFacing(
        SimWorld world,
        RoleList wave,
        MysteryCast thunder,
        bool isTrue,
        PartyRole role,
        bool useBasis)
    {
        if (role == wave[0] || role == wave[4])
        {
            var partnerRole = role == wave[0] ? wave[4] : wave[0];
            var partnerPos = world.Party.Get(partnerRole)?.Position ?? Vector3.Zero;
            return new TeachingFacing(UmadP4FullAi.EyeTarget(isTrue, partnerPos), Away: false, isTrue ? "真眼：面向BOSS" : "假眼：面对另一眼");
        }

        var down = useBasis ? UmadP4FullAi.Wave1GazeBasis(thunder).Down : Vector2.UnitY;
        var axis = new Vector3(down.X, 0f, down.Y);
        var playerPos = world.Party.Get(role)?.Position ?? Vector3.Zero;
        return isTrue
            ? new TeachingFacing(playerPos + axis * 8f, Away: true, "人群：背对双眼")
            : new TeachingFacing(playerPos - axis * 8f, Away: false, "人群：面向双眼中间");
    }

    // ===================== PHASE 5 LIVE LESSONS =====================

    internal static void AttachP5(UmadP5FullState state, SimWorld world, float timeShift = 0f, float endFightTime = float.MaxValue)
    {
        var t = world.Teaching;
        t.SetOverview(OverviewForStage(5));

        var t0 = state.PreTargetableSec;
        var tFlood = t0 + UmadP5FullScenario.FloodBaseSec;
        var tOrch1 = t0 + UmadP5FullScenario.Orchestra1BaseSec;
        var tCel = t0 + UmadP5FullScenario.CelestriadBaseSec;
        var tExa = t0 + UmadP5FullScenario.ExaflaresBaseSec;
        var tOrch2 = t0 + UmadP5FullScenario.Orchestra2BaseSec;
        var tFor = t0 + UmadP5FullScenario.ForsakenBaseSec;

        void ExplainP5(
            float fromFightTime,
            float duration,
            string title,
            string watchFor,
            string rule,
            Func<PartyRole, string> instruction,
            Func<PartyRole, Vector3?>? destination = null,
            Func<PartyRole, string?>? destinationLabel = null,
            Func<PartyRole, TeachingFacing?>? facing = null,
            Func<PartyRole, string?>? actionBadge = null,
            Func<PartyRole, IReadOnlyList<TeachingCallout>>? callouts = null,
            float quizRevealSeconds = 2.4f,
            Func<PartyRole, string?>? alternateNote = null,
            string principle = "",
            Func<PartyRole, Vector3, SimWorld, IReadOnlyList<TeachingVisual>>? visuals = null,
            TeachingWatchGuide? watchGuide = null)
            => ExplainShifted(t, timeShift, endFightTime, fromFightTime, duration, title, watchFor, rule, instruction,
                destination, destinationLabel, facing, actionBadge, callouts, quizRevealSeconds, alternateNote,
                principle, visuals, watchGuide: watchGuide);

        string RoleStackDesc(PartyRole role) => IsTank(role)
            ? "双T去【A点(正北)】2人分摊"
            : IsHealer(role)
                ? "双奶去【4点(西南)】2人分摊"
                : "4DPS去【3点(东南)】4人分摊";

        // Opening Chain Ultima + Role Stacks
        ExplainP5(
            t0 + 1.0f, 18.0f,
            "P5 开场 · 连续究极×4 & 魔击×3（A/4/3）",
            watchGuide: new TeachingWatchGuide(
                "看「连续究极×4」后无缝衔接职能分摊「魔击」(附带1s魔易伤)",
                "鸟野固定 A/4/3：双T=A(北)、双奶=4(西南)、4DPS=3(东南)，绝对不可重叠",
                WatchAnchorKind.Boss, AnchorTag: "连续究极后归位 A / 4 / 3"),
            watchFor: "先连砸4下全屏AOE【连续究极】，紧接着连点3轮职能分摊【魔击】！",
            rule: "鸟野固定职能点【A / 4 / 3】：双T=A点(北)、双奶=4点(西南)、4DPS=3点(东南)，三组绝对不能重叠！",
            instruction: role => $"推导：先开群减抬血吃4连究极，随后{Seat(role)}站稳【{RoleStackDesc(role)}】吃满3轮魔击！",
            destinationLabel: role => IsTank(role) ? "魔击：双T(A点)" : IsHealer(role) ? "魔击：双奶(4点)" : "魔击：4DPS(3点)",
            principle: "【魔击】每轮同时点名T(2人摊)+H(2人摊)+D(4人摊)且附带1秒魔法易伤，只要两组站近重叠就会瞬间双吃秒杀！");

        // Flood
        string[] quadNames = ["北(A侧)", "东(B侧)", "南(C侧)", "西(D侧)"];
        var floodDir = state.Flood.RotationClockwise ? "顺时针" : "逆时针";
        string FloodSpot(int tick) => quadNames[UmadP5FloodAi.QuadrantAt(state.Flood, tick)];
        var floodRoute = $"{FloodSpot(0)} → {FloodSpot(1)} → {FloodSpot(2)}";
        ExplainP5(
            tFlood + 0.5f, 11.2f,
            $"P5 · 洪水（旋转4连斜直线 · 2穿1）",
            watchGuide: new TeachingWatchGuide(
                "看第1、2波斜直线地火落点与旋转方向（顺时针 还是 逆时针）",
                "口诀【2穿1】：前两波公共安全区起步，第1、2波各炸完穿一次，随后站定",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看洪水1/2波落点与旋转方向"),
            watchFor: $"场上连刷4波斜直线地火（本把沿【{floodDir}】推进），同时每波点1人8人分摊【混沌洪水】！",
            rule: $"8人抱团从前两波公共安全区起步，沿{floodDir}走两次。第3、4波原地分摊。",
            instruction: role => $"{Seat(role)}跟团走【{floodRoute}】。第1波炸完穿一次，第2波炸完再穿一次，站定。",
            destinationLabel: _ => $"洪水2穿1({floodDir})",
            alternateNote: _ => "顺逆只改变移动方向。第1、2波判定后各穿一次，第3、4波站定。",
            principle: "每次进入刚判定过的水道。第二次移动的终点能同时躲开最后两波，保持集合吃完分摊。");

        // Maddening Orchestra 1
        AttachOrchestraLessons(t, timeShift, endFightTime, tOrch1, state.Orchestra1Wave1Holy, "1", RoleStackDesc, roleStackWaves: 2);

        // Celestriad intro
        ExplainP5(
            tCel + 0.5f, 8.5f,
            "P5 · 三星踩塔（看易伤与9塔分布）",
            watchGuide: new TeachingWatchGuide(
                "看自己状态栏 20s 火/冰/雷属性易伤（无易伤=闲人）+ 扫视场周9塔分布！",
                "易伤顺找异(顺时针踩下一色，第3轮回本色) ｜ 闲人从A逆时针踩双亮属性的第一座",
                WatchAnchorKind.SelfStatus, AnchorTag: "看状态栏火/冰/雷易伤(或闲人)"),
            watchFor: "状态栏出现20秒火/冰/雷属性易伤（6人有易伤、2人无易伤为闲人）；场周刷出冰/火/雷各3座相邻共9座塔！",
            rule: "口诀【易伤顺找异，闲人逆找双】：有易伤从同色塔顺时针找异色塔；无易伤闲人从A点逆时针踩双亮属性的第一座！",
            instruction: role =>
            {
                var own = state.Celestriad.PlayerDebuffElement[role];
                return own is null
                    ? $"推导：{Seat(role)}无属性易伤=【闲人】！每轮从A点逆时针找【亮2座】的属性，踩逆时针遇到的第一座！"
                    : $"推导：{Seat(role)}带【{ElemCn(own)}易伤】→ 绝不能踩{ElemCn(own)}塔！第1轮顺时针下一色、第2轮再顺时针下一色、第3轮易伤消失回踩【{ElemCn(own)}塔】！";
            },
            principle: "踩中与身上易伤同色的塔会直接暴毙，漏塔/少于2人同样会炸死！按“易伤顺时针绕、闲人逆时针补双亮塔”可100%保证每轮4塔恰好各2人。");

        float[] celStarts = [9.0f, 15.3f, 21.2f];
        float[] celEnds = [15.3f, 21.2f, 28.0f];
        for (var s = 0; s < 3; s++)
        {
            var set = s;
            var choice = state.Celestriad.AeroVariant[set];
            var choiceText = choice == CatastrophicChoice.Aero ? "[风] 龙卷(10m月环)→站塔【内半圈】贴BOSS！"
                : choice == CatastrophicChoice.Earth ? "[岩] 地震(10m钢铁)→站塔【外半圈】远离BOSS！"
                : "本轮无风土二选一，踩稳塔即可！";
            ExplainP5(
                tCel + celStarts[set],
                celEnds[set] - celStarts[set],
                $"三星踩塔 · 第 {set + 1}/3 轮{(choice == CatastrophicChoice.Aero ? " + 龙卷(站内)" : choice == CatastrophicChoice.Earth ? " + 地震(站外)" : "")}",
                watchGuide: set == 1
                    ? new TeachingWatchGuide(
                        "第2轮：看场周亮起的4座属性塔（哪种颜色亮2座），无风土二选一",
                        "易伤顺找异(下1色)、闲人从A逆找双亮属性的第一座；每塔恰好2人站稳",
                        WatchAnchorKind.ArenaEdge, AnchorTag: "看场周第2轮亮起的4座塔")
                    : new TeachingWatchGuide(
                        $"第{set + 1}/3轮：看场周亮起的4座塔 + 看BOSS二选一读条（龙卷 / 地震）！",
                        "易伤顺找异、闲人逆找双；风内土外：龙卷(月环)站塔内半圈、地震(钢铁)站塔外半圈",
                        WatchAnchorKind.ArenaEdge, AnchorTag: $"看第{set + 1}轮亮塔 + 龙卷/地震读条"),
                watchFor: $"本轮亮4座塔（【{ElemCn(state.Celestriad.DoubleElement[set])}】亮2座）；同时看二选一：{choiceText}",
                rule: "每塔恰好2人！风土口诀【风内土外】：龙卷=10m月环(站塔内半圈贴BOSS)、地震=10m钢铁(站塔外半圈远离BOSS)！",
                instruction: role =>
                {
                    var elem = state.Celestriad.ElementForSet(role, set);
                    var own = state.Celestriad.PlayerDebuffElement[role];
                    var why = own is null ? $"你是闲人→补踩双亮【{ElemCn(elem)}塔】" : $"你是{ElemCn(own)}易伤→顺时针轮到踩【{ElemCn(elem)}塔】";
                    var posTip = choice == CatastrophicChoice.Aero ? "，同时因【龙卷=月环】必须站在塔【内半圈】！"
                        : choice == CatastrophicChoice.Earth ? "，同时因【地震=钢铁】必须站在塔【外半圈】！"
                        : "，站稳双人塔即可！";
                    return $"推导：{Seat(role)}{why}（场地标【[选]本轮踩这座!】）{posTip}";
                },
                actionBadge: _ => choice == CatastrophicChoice.Aero
                    ? "[风] 龙卷(月环)！踩塔同时贴塔【内半圈】！"
                    : choice == CatastrophicChoice.Earth
                        ? "[岩] 地震(钢铁)！踩塔同时贴塔【外半圈】！"
                        : null,
                callouts: role =>
                {
                    var targetTower = ResolvePlayerCelestriadTower(state.Celestriad, set, role);
                    var list = new List<TeachingCallout>(4);
                    foreach (var ti in state.Celestriad.SetActiveTowers[set])
                    {
                        var tw = state.Celestriad.AllTowers[ti];
                        var isMine = targetTower != null && tw.RingIndex == targetTower.RingIndex;
                        list.Add(new TeachingCallout(
                            tw.Position,
                            isMine ? $"[选] 本轮踩这座({ElemCn(tw.Element)})!" : $"{ElemCn(tw.Element)}塔",
                            isMine ? ColorGreen : ColorGold,
                            isMine ? 2.1f : 1.4f,
                            IsAnswer: isMine));
                    }
                    return list;
                },
                alternateNote: role =>
                {
                    var own = state.Celestriad.PlayerDebuffElement[role];
                    var otherChoice = choice == CatastrophicChoice.Aero ? "若是【地震(钢铁)】则改为站塔外半圈远离BOSS。"
                        : choice == CatastrophicChoice.Earth ? "若是【龙卷(月环)】则改为站塔内半圈贴近BOSS。"
                        : "1/3轮会配合二选一：龙卷(月环)站内半圈、地震(钢铁)站外半圈。";
                    return own is null
                        ? $"换身份：若抽到属性易伤，则按自身易伤顺时针依次踩下一色塔（第3轮易伤消后回本色）。{otherChoice}"
                        : $"换身份：若抽到无易伤闲人，则每轮从A逆时针踩双亮属性的第一座。{otherChoice}";
                },
                principle: "每座塔恰好需2人分摊且不可踩同色易伤；第1、3轮叠加10m半径的龙卷月环或地震钢铁，而塔圈恰好跨在10m线上，所以必须靠塔内/外半圈精准站位！",
                visuals: (role, _, _) =>
                {
                    var list = new List<TeachingVisual>(6);
                    if (choice == CatastrophicChoice.Aero)
                        list.Add(new TeachingVisual.Circle(Vector3.Zero, 10.0f, FillSafe, BorderSafe, "龙卷安全内圈(10m)"));
                    else if (choice == CatastrophicChoice.Earth)
                        list.Add(new TeachingVisual.Circle(Vector3.Zero, 10.0f, FillDanger, BorderDanger, "地震危险钢铁(10m)"));
                    var mine = ResolvePlayerCelestriadTower(state.Celestriad, set, role);
                    foreach (var ti in state.Celestriad.SetActiveTowers[set])
                    {
                        var tw = state.Celestriad.AllTowers[ti];
                        var isMine = mine != null && tw.RingIndex == mine.RingIndex;
                        list.Add(new TeachingVisual.Circle(tw.Position, 3.0f, isMine ? FillSafe : FillAmber, isMine ? BorderSafe : BorderAmber, isMine ? $"✓ 你的{ElemCn(tw.Element)}塔" : $"{ElemCn(tw.Element)}塔", Pulse: isMine));
                    }
                    return list;
                });
        }

        // Chain Ultima 2 + Role Stacks 2
        ExplainP5(
            t0 + 84.5f, 12.0f,
            "P5 · 连续究极×4 & 魔击×2（A/4/3）",
            watchGuide: new TeachingWatchGuide(
                "吃满4连究极后立刻回 A / 4 / 3 职能点吃 2 轮魔击",
                "双T=A点、双奶=4点、4DPS=3点；吃完抬头看场北准备6波步进地火",
                WatchAnchorKind.Boss, AnchorTag: "回 A/4/3 吃魔击 · 准备北侧地火"),
            watchFor: "再次4连全屏AOE【连续究极】，随后接2轮【魔击】职能分摊！",
            rule: "回固定职能点：双T=A点、双奶=4点、4DPS=3点，吃完准备躲【混沌末世】6波步进地火！",
            instruction: role => $"{Seat(role)}：吃满4连究极群减群抬，立刻站稳【{RoleStackDesc(role)}】吃2轮魔击！",
            principle: "与开场完全相同的4连AOE+魔击三堆分摊，绝不跨堆防魔易伤重叠秒杀。");

        // Exaflares + Spread
        ExplainP5(
            tExa + 0.5f, 21.5f,
            "P5 · 混沌末世（6波步进地火）",
            watchGuide: new TeachingWatchGuide(
                "盯场北 1点钟与 2点钟方向交替刷出的 6 波步进地火起点与走廊！",
                "前一波刚炸过立刻切入它的空地左右穿行，宁停1GCD绝不贪读条硬吃地火",
                WatchAnchorKind.WorldPoint, WorldAnchor: P5NorthExaAnchor, AnchorTag: "看场北 1点/2点 刷出的6波地火"),
            watchFor: "从场北1点钟与2点钟方向交替刷出共6波步进圆形地火（每波两排平行推进）！",
            rule: "盯紧地火起点方向找两波之间的安全走廊，前一波落过立刻切入它的空位左右穿行！",
            instruction: role => $"{Seat(role)}：紧盯6波地火推进节奏，前一波刚炸立刻切入刚炸过的空地，宁停一GCD绝不贪读条吃地火！",
            principle: "步进圆地火范围大且连续6波，踩中即死/吃重伤降；第6波刚落立刻接全员8人分散【混沌涡旋】！");

        ExplainP5(
            tExa + 22.0f, 3.6f,
            "P5 · 混沌涡旋（立刻8人分散！）",
            watchGuide: new TeachingWatchGuide(
                "第6波地火刚落地瞬间全员点名大圆分散！立刻环顾身边队友间距",
                "T与近战在内圈散开、奶妈与远程去外圈散开，互相拉开 8~10m 绝不重叠",
                WatchAnchorKind.ArenaEdge, AnchorTag: "第6波地火一落立刻8人分散"),
            watchFor: "第6波地火刚一落地，紧接着全员点名【混沌涡旋】8人分散！",
            rule: "T与近战在内圈分散、奶妈与远程去外圈分散，互相拉开约 8~10m 距离防重叠即死！",
            instruction: role => $"推导：第6波地火结束立刻分散→ {Seat(role)}去【{(IsTank(role) || role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB ? "内圈单人分散位" : "外圈单人分散位")}】，远离所有队友！",
            actionBadge: _ => "[分散] 混沌涡旋！立刻8人分散远离队友！",
            principle: "【混沌涡旋】是对全员8人的大圆分散判定，刚躲完地火容易扎堆，必须第一时间拉开间距防重叠秒杀！");

        // Maddening Orchestra 2
        AttachOrchestraLessons(t, timeShift, endFightTime, tOrch2, state.Orchestra2Wave1Holy, "2", RoleStackDesc, roleStackWaves: 3);

        // Forsaken Null
        ExplainP5(
            tFor, 45.0f,
            "P5 最终 · 遗弃末世（4点起跑顺时针90°分摊×4）",
            watchGuide: new TeachingWatchGuide(
                "看每轮场上永久刷出的 2 个即死紫圈（踩线即死且无法复活！）",
                "固定【4点(西南)起跑，顺时针90°分摊4轮：4→1→2→3→回4】，全程绕紫圈全力斩杀",
                WatchAnchorKind.ArenaEdge, AnchorTag: "看场边即死紫圈 · 4点顺时针分摊"),
            watchFor: "连续4轮高伤全屏AOE + 8人分摊，每轮还会永久刷出2个【即死紫圈】（碰线即死且无法复活！）！",
            rule: "鸟野固定路线：【4点(西南)起跑，每轮出圈后顺时针走90°分摊（4→1→2→3→回4）】，黄圈出现再动，沿内侧通过，紫圈位置会变！",
            instruction: role => $"{Seat(role)}：{ForsakenInstruction(state.ForsakenBaits, state.ForsakenStacksResolved)}",
            actionBadge: _ => "[紫圈] 绕开即死紫圈！跟大团4点起跑顺时针90°分摊！",
            principle: "最终狂暴阶段：每轮刷出的永久紫圈碰触即死且不可复活，同时连续4轮高伤全屏+8人分摊，必须全团统一顺时针90°推进并在狂暴前打死BOSS！");
    }

    private static void AttachOrchestraLessons(
        MechanicTeaching t,
        float timeShift,
        float endFightTime,
        float tOrch,
        IReadOnlyList<PartyRole> wave1Holy,
        string indexLabel,
        Func<PartyRole, string> roleStackDesc,
        int roleStackWaves)
    {
        var wave1Set = new HashSet<PartyRole>(wave1Holy);

        ExplainShifted(
            t, timeShift, endFightTime,
            tOrch - 2.6f, 8.6f,
            $"癫狂交响曲 {indexLabel} · 第1波（正八方分散）",
            watchGuide: new TeachingWatchGuide(
                "站正八方！非T盯紧自己第1波有没有吃到【神圣】；双T看状态栏拿了核爆还是神圣",
                "MT北/ST东北/H1西/H2南/D1西南/D2东南/D3西北/D4东；记住自己1波是否中神圣",
                WatchAnchorKind.SelfStatus, AnchorTag: "正八方 · 看1波是否吃神圣/双T状态"),
            watchFor: "先炸双T【核爆】+ 随机3名非T【神圣】！非T盯紧自己第1波有没有吃到神圣，双T盯紧自己拿了核爆还是神圣！",
            rule: "鸟野正八方：MT北、ST东北、H1西、H2南(C)、D1西南、D2东南、D3西北、D4东！",
            instruction: role => IsTank(role)
                ? $"推导：你是T({Seat(role)})→ 站北/东北吃第1波【核爆】，同时看状态栏拿了【顺手核爆(等下去A场边)】还是【顺手神圣(等下挑衅A开无敌)】！"
                : $"推导：{Seat(role)}站稳正八方！本把第1波你【{(wave1Set.Contains(role) ? "会吃到神圣(带易伤) → 第2波必须立刻退外圈(12m)！" : "不会吃神圣(无易伤) → 第2波必须进内圈(8m)帮引导！")}】",
            principle: "第1波先给3名非T砸神圣并挂易伤（再吃必死），同时分别给1仇挂25m大核爆、2仇挂神圣分摊，为紧接而来的第2、3波埋下伏笔。");

        ExplainShifted(
            t, timeShift, endFightTime,
            tOrch + 6.0f, 3.3f,
            $"癫狂交响曲 {indexLabel} · 第2波（内3外3进出）",
            watchGuide: new TeachingWatchGuide(
                "核对第1波自己有没有吃过神圣(带易伤再吃即死！)",
                "吃过神圣退【外圈12m】 ｜ 没吃神圣进【内圈8m】引导；双T北侧分摊后神圣T先挑衅，换仇再分开",
                WatchAnchorKind.SelfStatus, AnchorTag: "按1波是否吃神圣进内/退外"),
            watchFor: "第2波锁定离BOSS【最近的3人】再砸3发神圣，同时双T吃【混沌核爆】分摊死刑！",
            rule: "第1波吃过神圣的3人必须退【外圈(12m)】防再吃即死；没吃的3人贴【内圈(8m)】引导神圣；双T北侧分摊切勿进目标圈抢神圣！",
            instruction: role => IsTank(role)
                ? $"推导：双T({Seat(role)})北侧靠拢分摊【混沌核爆】，别进目标圈。分摊后神圣T立即挑衅，换仇完成核爆T再走！"
                : wave1Set.Contains(role)
                    ? $"推导：{Seat(role)}第1波吃过神圣(再吃即死) → 立刻【退到外圈(12m)】！"
                    : $"推导：{Seat(role)}第1波没吃神圣 → 立刻【贴进内圈(8m)】把第2波神圣引导走！",
            actionBadge: role => IsTank(role) ? null : wave1Set.Contains(role) ? "<< 第1波吃过神圣！立刻退外圈！" : ">> 第1波没吃神圣！立刻进内圈引导！",
            alternateNote: role => IsTank(role)
                ? "双T第2波分摊时别进目标圈抢神圣，分摊后神圣T先挑衅，核爆T再去A最北场边，神圣T在A开无敌！"
                : wave1Set.Contains(role)
                    ? "换点名：若第1波没吃到神圣，第2波必须进内圈(8m)替团队引导第2轮神圣！"
                    : "换点名：若第1波吃过神圣，第2波必须立刻退到外圈(12m)，再吃一次神圣直接秒杀！",
            principle: "第2波神圣专门点离BOSS最近的3人，所以1波吃过的3人必须退外、没吃的3人必须进内，双T也不能进目标圈抢距离！");

        ExplainShifted(
            t, timeShift, endFightTime,
            tOrch + 9.3f, 3.9f,
            $"癫狂交响曲 {indexLabel} · 第3波（核爆A边 · 人群C！）",
            watchGuide: new TeachingWatchGuide(
                "双T看状态栏「顺手核爆/神圣」，其余6人看A北方向25m超大核爆！",
                "确认神圣T已挑衅，核爆T去A最北场边(18.5m)、神圣T在A开无敌；其余6人开疾跑去C点(正南)",
                WatchAnchorKind.SelfStatus, AnchorTag: "双T核爆A边/神圣无敌 · 人群去C"),
            watchFor: "按第一轮状态处理。核爆 T 去 A 场边，神圣 T 换仇后在 A 内开无敌，其他人去 C。",
            rule: "确认换仇后核爆T跑去【A点最北场边(18.5m)】；神圣T【在A点内侧开无敌单吃】；其余6人开疾跑去【C点(正南)】躲25m大核爆！",
            instruction: role => IsTank(role)
                ? $"推导：你是T({Seat(role)})→ 看状态栏！神圣T挑衅后，带【核爆】再跑A最北场边(18.5m)；带【神圣】保持一仇在A点开无敌单吃（防止BOSS乱跑）！"
                : $"推导：25m超大核爆在A点最北炸开→ {Seat(role)}立刻开疾跑冲去【C点(正南)】拉满距离安全躲避！",
            actionBadge: role => IsTank(role) ? "[死刑] 先换仇再分开，核爆T去A最北场边 / 神圣T在A开无敌！" : "[疾跑] 立刻开疾跑去 C点(正南) 躲 25m 大核爆！",
            principle: "第一轮核爆持有者的核爆半径为25m，只有核爆T贴死A最北边、人群贴C最南边才能躲开；神圣T必须先挑衅并在A点开无敌单吃，才不会把BOSS拉偏害坏后面三星！");

        ExplainShifted(
            t, timeShift, endFightTime,
            tOrch + 13.2f, roleStackWaves == 3 ? 11.2f : 7.5f,
            $"癫狂交响曲 {indexLabel} 收尾 · 魔击×{roleStackWaves}（A/4/3）",
            watchGuide: new TeachingWatchGuide(
                $"交响曲结束无缝接 {roleStackWaves} 轮魔击职能分摊，立刻各自归位！",
                "双T=A(北)、双奶=4(西南)、4DPS=3(东南)，拉稳间距绝不重叠",
                WatchAnchorKind.ArenaEdge, AnchorTag: $"归位 A / 4 / 3 吃 {roleStackWaves} 轮魔击"),
            watchFor: $"紧接 {roleStackWaves} 轮职能分摊【魔击】，绝不可重叠！",
            rule: "迅速回到固定职能点：双T=A点、双奶=4点、4DPS=3点！",
            instruction: role => $"{Seat(role)}：立刻归位到【{roleStackDesc(role)}】吃满连续{roleStackWaves}轮魔击！",
            principle: "交响曲刚结束无缝衔接魔击职能分摊，第一时间回到A/4/3防魔易伤重叠秒杀。");
    }

    private static CelestriadTower? ResolvePlayerCelestriadTower(UmadP5CelestriadState cel, int set, PartyRole role)
    {
        var own = cel.PlayerDebuffElement[role];
        var targetElement = cel.ElementForSet(role, set);
        var matching = cel.SetActiveTowers[set]
            .Select(i => cel.AllTowers[i])
            .Where(t => t.Element == targetElement)
            .ToArray();
        if (matching.Length == 0) return null;
        return own is null && matching.Length > 1 ? matching[1] : matching[0];
    }

    private static readonly string[] ForsakenRoute = ["4点(西南)", "1点(西北)", "2点(东北)", "3点(东南)"];

    internal static string ForsakenInstruction(int baits, int resolved)
    {
        if (resolved >= 4) return "4轮分摊全部结束！全力爆发，在最终狂暴前斩杀凯夫卡！";
        if (baits == resolved)
            return $"第{resolved + 1}轮：在{ForsakenRoute[resolved]}抱团引导，等黄圈出现再动，走内侧避开紫圈！";
        return $"第{baits}轮：顺时针去{ForsakenRoute[baits % 4]}，抱团等分摊结算，注意抬血！";
    }

    internal static string EndPlan(int index, bool past) => index == 3
        ? past ? "过去终结→八塔后A点集合留在A" : "未来终结→八塔后A点集合引导再穿C"
        : past ? "过去终结→新塔之间" : "未来终结→新塔对面";

    internal static string EmbracePlan(UltimateEmbraceMode mode) => mode switch
    {
        UltimateEmbraceMode.MtSolo => "MT保持一仇在北侧开无敌单吃，ST避开正面",
        UltimateEmbraceMode.StSolo => "ST提前挑衅在北侧开无敌单吃，MT避开正面",
        _ => "双T在北侧重合开减伤分摊",
    };

    private static string ElemCn(CelestriadElement e)
        => e == CelestriadElement.Fire ? "火" : e == CelestriadElement.Ice ? "冰" : "雷";
}
