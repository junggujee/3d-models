using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    public enum ItemType { Consumable, Weapon, Material, Key, Armor, Artifact }
    public enum IconKind { Potion, Bread, Dust, Shard, Feather, Sword, Key, Headband, Artifact, Peanut }

    /// <summary>아이템 정의(데이터). 새 아이템은 ItemDatabase 목록에 한 줄 추가하면 됨.</summary>
    public class ItemDef
    {
        public string id, name, description; public ItemType type; public IconKind icon; public Color color; public int maxStack = 99, value = 10;
        public float heal, stamina;                 // 소모품 효과
        public float damageMultiplier = 1f; public float hue = -1f;   // 무기: 공격력 배율, 칼날 색(-1 = 무지개)
        [Tooltip("무기 묶음(WeaponKits: spark · shield · dual) — 스킬·방어·고유 효과")] public string kit = "";
        [Header("장비")] public EquipSlot slot = EquipSlot.None; [Tooltip("등급 S · A · B · C")] public string grade = ""; public EquipStats stats;
        [Tooltip("몸에 붙는 3D 모양(Resources 경로, 비우면 없음) · 붙는 뼈. 여러 부품이면 \"경로@뼈|경로@뼈\" (예: 로브 몸통@hips|두건@head)")] public string model; public string attachBone = "head";
        public bool Stackable => type != ItemType.Weapon && type != ItemType.Key && type != ItemType.Armor && type != ItemType.Artifact;
        public bool Equippable => type == ItemType.Weapon || type == ItemType.Armor || type == ItemType.Artifact;
        public EquipSlot Slot => type == ItemType.Weapon ? EquipSlot.Weapon : type == ItemType.Artifact ? EquipSlot.Artifact : slot;
        public string TypeLabel => type switch
        {
            ItemType.Consumable => "소모품", ItemType.Weapon => "무기", ItemType.Material => "재료", ItemType.Armor => "방어구 · " + EquipmentMath.SlotName(slot), ItemType.Artifact => "마법 아티팩트", _ => "중요 물품",
        };
        /// <summary>등급 색(S 하늘 · A 초록 · B 파랑 · C 회색).</summary>
        public static Color GradeColor(string g) => g switch { "S" => new Color(0.45f, 0.95f, 1f), "A" => new Color(0.55f, 0.95f, 0.45f), "B" => new Color(0.45f, 0.65f, 1f), _ => new Color(0.75f, 0.75f, 0.75f) };
    }

    public static class ItemDatabase
    {
        static readonly Dictionary<string, ItemDef> map = new(); static readonly List<ItemDef> all = new();
        static void Add(ItemDef d) { map[d.id] = d; all.Add(d); }
        public static ItemDef Get(string id) => id != null && map.TryGetValue(id, out var d) ? d : null;
        public static IReadOnlyList<ItemDef> All => all;

        static ItemDatabase()
        {
            Add(new ItemDef { id = "potion_red", name = "붉은 약병", type = ItemType.Consumable, icon = IconKind.Potion, color = new Color(0.85f, 0.15f, 0.2f), heal = 50, maxStack = 20, value = 30, description = "따뜻한 열매즙을 졸여 만든 약. 마시면 체력이 크게 회복된다." });
            Add(new ItemDef { id = "potion_blue", name = "푸른 바람병", type = ItemType.Consumable, icon = IconKind.Potion, color = new Color(0.2f, 0.55f, 0.95f), stamina = 100, maxStack = 20, value = 25, description = "마시면 숨이 트이고 몸이 가벼워져 스태미나가 가득 찬다." });
            Add(new ItemDef { id = "bread", name = "달콤한 빵", type = ItemType.Consumable, icon = IconKind.Bread, color = new Color(0.86f, 0.62f, 0.3f), heal = 20, maxStack = 30, value = 8, description = "갓 구운 빵. 폭신하고 달콤해서 기운이 조금 난다." });
            Add(new ItemDef { id = "dust_fire", name = "불꽃 가루", type = ItemType.Material, icon = IconKind.Dust, color = new Color(1f, 0.55f, 0.1f), value = 12, description = "스파크 검에서 튀어 나온 불꽃이 굳은 가루. 대장장이가 좋아한다." });
            Add(new ItemDef { id = "shard_star", name = "별조각", type = ItemType.Material, icon = IconKind.Shard, color = new Color(1f, 0.9f, 0.4f), value = 40, description = "밤하늘에서 떨어진 작은 조각. 검을 담금질하는 데 쓰인다." });
            Add(new ItemDef { id = "feather_silver", name = "은빛 깃털", type = ItemType.Material, icon = IconKind.Feather, color = new Color(0.78f, 0.84f, 0.92f), value = 55, description = "달빛 아래서만 보이는 희귀한 깃털." });
            // ── 레이저 블레이더 작업대 재료(3 × 3 — 방망이 조각 대각선 2 · 사골곰뼈 2 · 무지개 진주 1)
            Add(new ItemDef { id = "rainbow_pearl", name = "무지개 진주", type = ItemType.Material, grade = "S", icon = IconKind.Shard, color = new Color(0.95f, 0.82f, 1f), maxStack = 5, value = 400,
                description = "고래고래 임금님을 이기면 받는 진주. 빛을 비추면 일곱 빛깔로 일렁인다. 레이저 블레이더의 한가운데에 박힌다." });
            Add(new ItemDef { id = "bear_bone", name = "사골곰뼈", type = ItemType.Material, grade = "A", icon = IconKind.Artifact, color = new Color(0.96f, 0.92f, 0.82f), maxStack = 10, value = 150,
                description = "곰곰이 보스가 아끼던 커다란 뼈. 오래 우려도 단단하다. 레이저 블레이더의 손잡이 심으로 쓴다." });
            Add(new ItemDef { id = "bear_oil", name = "곰기름", type = ItemType.Material, grade = "B", icon = IconKind.Potion, color = new Color(0.95f, 0.72f, 0.3f), maxStack = 20, value = 80,
                description = "곰곰이가 겨울잠을 위해 모아 둔 진한 기름. 노랗게 반짝이고 고소한 냄새가 난다. 누군가 꼭 필요로 할 것 같다(퀘스트 재료)." });
            // ── 지하 광산 노역장(하프프 왕국 구래성 지하감옥)
            Add(new ItemDef { id = "prison_pickaxe", name = "노역용 곡괭이", type = ItemType.Key, icon = IconKind.Sword, color = new Color(0.55f, 0.5f, 0.45f), maxStack = 1, value = 0,
                description = "간수 하프가 빌려준 낡은 곡괭이. 손잡이에 '노역장 비품 — 꼭 돌려줄 것'이라고 새겨져 있다." });
            Add(new ItemDef { id = "stone_rubble", name = "돌덩이", type = ItemType.Material, grade = "D", icon = IconKind.Shard, color = new Color(0.6f, 0.5f, 0.42f), maxStack = 99, value = 1,
                description = "바위를 캐면 나오는 돌덩이. 노역 할당량은 이걸로 센다. 간수 하프에게 12개를 내면 풀려난다." });
            Add(new ItemDef { id = "ore_copper", name = "구리 광석", type = ItemType.Material, grade = "C", icon = IconKind.Shard, color = new Color(0.85f, 0.45f, 0.2f), maxStack = 99, value = 12, description = "붉은 구릿빛 광석. 노역장 바위에서 흔히 나온다." });
            Add(new ItemDef { id = "ore_iron", name = "철 광석", type = ItemType.Material, grade = "B", icon = IconKind.Shard, color = new Color(0.45f, 0.45f, 0.5f), maxStack = 99, value = 30, description = "묵직한 잿빛 광석. 대장장이들이 좋아한다." });
            Add(new ItemDef { id = "dolphin_stone", name = "돌고래스톤", type = ItemType.Material, grade = "SS", icon = IconKind.Shard, color = new Color(0.35f, 0.7f, 1f), maxStack = 20, value = 600,
                description = "돌고래 모양으로 굳은 푸른 보석. 구래성 노역장 깊은 곳에서 아주 드물게 나온다. 귀에 대면 끼룩끼룩 바닷소리가 난다는 소문." });
            Add(new ItemDef { id = "ore_silver", name = "은 광석", type = ItemType.Material, grade = "A", icon = IconKind.Shard, color = new Color(0.85f, 0.88f, 0.94f), maxStack = 99, value = 80, description = "달빛처럼 하얗게 빛나는 광석." });
            // ── 대장간(풍선고래)에서 만드는 장신구
            Add(new ItemDef { id = "ring_pearl", name = "용궁 진주 반지", type = ItemType.Artifact, grade = "A", icon = IconKind.Artifact, color = new Color(0.86f, 0.92f, 0.98f), maxStack = 1, value = 300,
                              stats = new EquipStats { finalPower = 1, health = 20f },
                              description = "용궁의 진주를 박은 반지. 끼고 있으면 마음이 가라앉아 코인이 야무지게 떨어진다." });
            Add(new ItemDef { id = "lucky_whale_ring", name = "행운의 고래반지", type = ItemType.Artifact, grade = "A", icon = IconKind.Artifact, color = new Color(0.4f, 0.7f, 1f), maxStack = 1, value = 450,
                              stats = new EquipStats { health = 10f }, description = "은 고리에 파란 아기 고래가 앉아 있다. 스킬을 적에게 맞히면 준 피해만큼 정신력이 조금 돌아온다(피해 15 당 1, 한 번에 최대 4). 기본 공격은 해당 없음." });
            Add(new ItemDef { id = "charm_tremor", name = "진동 부적", type = ItemType.Artifact, grade = "A", icon = IconKind.Artifact, color = new Color(0.98f, 0.72f, 0.25f), maxStack = 1, value = 280,
                              stats = new EquipStats { attack = 2.5f, evadePower = 1 },
                              description = "맨두의 진동 코어를 깎아 만든 부적. 쥐고 있으면 손끝이 찌릿찌릿, 때릴 때마다 울림이 더 멀리 간다." });
            // ── 레이저 블레이더 제작 재료(성문 지기 맨두를 쓰러뜨리면 나옴)
            Add(new ItemDef { id = "mandu_core", name = "맨두의 진동 코어", type = ItemType.Material, grade = "S", icon = IconKind.Artifact, color = new Color(0.95f, 0.8f, 0.2f), maxStack = 5, value = 500,
                description = "맨두를 쓰러뜨리면 모자 속에서 데구루루 굴러 나오는 노란 결정. 쥐고 있으면 손이 찌릿찌릿 떨린다. 레이저 블레이더의 심장이 된다." });
            Add(new ItemDef { id = "bat_alloy", name = "파란 방망이 조각", type = ItemType.Material, grade = "A", icon = IconKind.Shard, color = new Color(0.25f, 0.6f, 0.95f), maxStack = 20, value = 90,
                description = "맨두의 파란 야구방망이에서 떨어져 나온 조각. 가볍고 단단해서 광선검의 자루로 쓰기 좋다. 레이저 블레이더 제작 재료." });
            Add(new ItemDef { id = "peanut_bread", name = "땅콩빵", type = ItemType.Material, icon = IconKind.Peanut, color = new Color(0.86f, 0.66f, 0.38f), maxStack = 10, value = 60,
                description = "땅콩빵 조각 9개를 꾹꾹 뭉쳐 구운 동그란 땅콩빵. 고소한 냄새가 솔솔." });
            // ── 선착장 낚시(Crafting/FishMath · World/Fishing) ──
            Add(new ItemDef { id = "fishing_rod", name = "철썩이의 낚싯대", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.6f, 0.4f, 0.2f), maxStack = 1, value = 0,
                description = "어부 철썩이가 빌려준 대나무 낚싯대. 선착장 다리의 낚시터에서 F 로 던진다. 찌가 쏙 들어가며 느낌표가 뜨면 재빨리 클릭, 그다음엔 마구 연타!" });
            Add(new ItemDef { id = "fish_anchovy", name = "멸치", type = ItemType.Material, grade = "C", icon = IconKind.Shard, color = new Color(0.7f, 0.78f, 0.85f), maxStack = 50, value = 5,
                description = "은빛으로 반짝이는 작은 멸치. 한 마리로는 배가 안 차지만 국물 맛을 내는 데는 최고다(재료)." });
            Add(new ItemDef { id = "fish_mackerel", name = "고등어", type = ItemType.Consumable, grade = "B", icon = IconKind.Bread, color = new Color(0.35f, 0.55f, 0.75f), heal = 35, maxStack = 20, value = 18,
                description = "등이 푸른 고등어. 구워 먹으면 고소하다. 먹으면 체력이 조금 회복된다." });
            Add(new ItemDef { id = "fish_flounder", name = "넙치", type = ItemType.Material, grade = "B", icon = IconKind.Shard, color = new Color(0.62f, 0.52f, 0.4f), maxStack = 20, value = 25,
                description = "납작한 넙치. 두 눈이 한쪽에 몰려 있다. 어부 철썩이가 넙치 요리를 하고 싶어 한다(퀘스트 재료)." });
            Add(new ItemDef { id = "fish_snapper", name = "도미", type = ItemType.Consumable, grade = "A", icon = IconKind.Bread, color = new Color(0.95f, 0.45f, 0.45f), heal = 70, maxStack = 20, value = 45,
                description = "분홍빛 도미. 잔칫상에 오르는 귀한 생선이다. 먹으면 체력이 많이 회복된다." });
            Add(new ItemDef { id = "fish_salmon", name = "연어", type = ItemType.Consumable, grade = "S", icon = IconKind.Bread, color = new Color(1f, 0.55f, 0.35f), heal = 120, maxStack = 10, value = 90,
                description = "통통하게 살 오른 연어. 곰곰이가 잠꼬대로 찾던 바로 그것. 먹으면 체력이 아주 많이 회복된다." });
            Add(new ItemDef { id = "squid", name = "오징어", type = ItemType.Material, grade = "SS", icon = IconKind.Artifact, color = new Color(0.95f, 0.8f, 0.85f), maxStack = 10, value = 300,
                description = "선착장 낚시의 최고 등급(4%). 열 개의 다리를 꿈틀대는 커다란 오징어. 먹물이 반짝인다 — 귀한 재료." });
            Add(new ItemDef { id = "bear_honey", name = "곰꿀", type = ItemType.Consumable, grade = "A", icon = IconKind.Potion, color = new Color(1f, 0.6f, 0.15f), heal = 80, maxStack = 10, value = 120,
                description = "곰곰이를 쓰다듬으면 기분이 좋아져서 슬쩍 내어 주는 진한 곰꿀. 곰곰이가 겨울잠 동안 아껴 먹는 비상식량이다. 먹으면 체력이 많이 회복된다." });
            Add(new ItemDef { id = "honey", name = "꿀", type = ItemType.Material, grade = "S", icon = IconKind.Potion, color = new Color(1f, 0.75f, 0.2f), maxStack = 10, value = 40,
                description = "금빛으로 반짝이는 끈적한 꿀. 구래성 노역장 바위 틈에서 가끔 흘러나온다(6%). 땅콩빵과 합치면 꿀바른 땅콩빵." });
            Add(new ItemDef { id = "honey_peanut_bread", name = "꿀바른 땅콩빵", type = ItemType.Key, icon = IconKind.Peanut, color = new Color(1f, 0.78f, 0.3f), maxStack = 1, value = 0,
                description = "땅콩빵에 꿀을 듬뿍 바른 특별한 빵. 성문 지기 맨두가 가장 좋아한다는 소문이 있다맨두." });
            Add(new ItemDef { id = "royal_pearl", name = "임금님의 무지개 진주", type = ItemType.Key, icon = IconKind.Shard, color = new Color(0.9f, 0.82f, 1f), maxStack = 1, value = 0,
                description = "용궁의 고래고래 임금님이 '친구가 된 기념'이라며 준 진주. 빛에 비추면 무지개가 일렁인다. 어부 철썩이에게 보여 주자." });
            Add(new ItemDef { id = "key_old", name = "낡은 열쇠", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.75f, 0.6f, 0.25f), maxStack = 1, value = 0, description = "어느 문을 여는 열쇠인지는 아무도 기억하지 못한다." });
            Add(new ItemDef { id = "sword_spark", name = "스타 스파크 검", type = ItemType.Weapon, grade = "B", icon = IconKind.Sword, color = new Color(0.55f, 0.6f, 0.7f), damageMultiplier = 1f, hue = -1f, maxStack = 1, value = 100, kit = "spark", description = "무지개빛 날이 흐르는 검. 휘두를 때마다 불꽃이 튄다." });
            Add(new ItemDef { id = "sword_frost", name = "서리 스파크 검", type = ItemType.Weapon, grade = "A", icon = IconKind.Sword, color = new Color(0.4f, 0.85f, 1f), damageMultiplier = 1.25f, hue = 0.52f, maxStack = 1, value = 260, kit = "spark", description = "차가운 푸른 불꽃이 어린 검. 공격력 +25%." });
            Add(new ItemDef { id = "pillow_shield", name = "베개 방패", type = ItemType.Weapon, grade = "A", icon = IconKind.Peanut, color = new Color(0.95f, 0.92f, 0.84f), damageMultiplier = 0.95f, hue = -1f, maxStack = 1, value = 300, kit = "shield",
                              stats = new EquipStats { health = 20 }, model = "Weapons/PillowShield@arm.L",
                              description = "땅콩빵을 꿰매 만든 푹신한 방패. 방어 위력(14+5)이 높아 공격을 잘 막고, 합에서 이기면 포근한 보호막이 생긴다." });
            Add(new ItemDef { id = "spin_blades", name = "회전 쌍검", type = ItemType.Weapon, grade = "S", icon = IconKind.Sword, color = new Color(0.6f, 0.75f, 1f), damageMultiplier = 1.2f, hue = -1f, maxStack = 1, value = 420, kit = "dual",
                              stats = new EquipStats { damageReduction = 0.06f }, model = "Weapons/SpinBlade_R@hand.R|Weapons/SpinBlade_L@arm.L",
                              description = "손잡이 끝에서 두 날이 바람개비처럼 도는 쌍검. 공격·방어 모두 높고, 싸울수록 결투 고조로 더 빨리 돈다." });
            Add(new ItemDef { id = "laser_blader", name = "레이저 블레이더", type = ItemType.Weapon, grade = "S", icon = IconKind.Sword, color = new Color(0.35f, 0.75f, 1f), damageMultiplier = 1.3f, hue = -1f, maxStack = 1, value = 680, kit = "laser",
                              stats = new EquipStats { damageReduction = 0.08f, finalPower = 1 }, model = "Weapons/LaserBlader@hand.R",
                              description = "가운데 고리를 양손으로 쥐고 돌리는 푸른 광선검. 회전 쌍검보다 넓게 베고, 지나간 자리에 푸른 광선 잔상과 빛 가루가 남는다." });
            Add(new ItemDef { id = "sword_ember", name = "불씨 스파크 검", type = ItemType.Weapon, grade = "S", icon = IconKind.Sword, color = new Color(1f, 0.45f, 0.1f), damageMultiplier = 1.5f, hue = 0.05f, maxStack = 1, value = 520, description = "꺼지지 않는 불씨가 깃든 검. 공격력 +50%." });
            // ── 방어구·장신구(머리·가슴·다리·발) · 마법 아티팩트 — slot·grade·stats 만 정하면 장비 화면·능력치에 바로 들어감
            Add(new ItemDef { id = "headband_blue", name = "파란 머리띠", type = ItemType.Armor, slot = EquipSlot.Head, grade = "B", icon = IconKind.Headband, color = new Color(0.62f, 0.82f, 0.95f), maxStack = 1, value = 80,
                              stats = new EquipStats { finalPower = 1 }, model = "Equipment/Headband_Blue", attachBone = "head",
                              description = "보송보송한 하늘색 머리띠. 쓰고 있으면 마음이 차분해져 코인을 한 번 더 힘껏 던진다." });
            // ── 거북선 보스 고순신 보상(blender/build_go_rewards.py — 3D 모양·아이콘)
            Add(new ItemDef { id = "yi_armor", name = "이순신의 갑옷", type = ItemType.Armor, slot = EquipSlot.Chest, grade = "S", icon = IconKind.Artifact, color = new Color(0.12f, 0.2f, 0.5f), maxStack = 1, value = 900,
                              stats = new EquipStats { health = 60, damageReduction = 0.15f, guard = 0.1f }, model = "Equipment/YiArmor_Body@hips|Equipment/YiArmor_PadL@arm.L|Equipment/YiArmor_PadR@arm.R",
                              description = "고순신이 \"원래 주인께 물려받은 것이다 끼룩\" 하며 아끼던 남색 두정갑. 놋쇠 징이 촘촘하고 가슴에 호심경이 빛난다. 입으면 몸이 든든해지고 막기가 단단해진다." });
            Add(new ItemDef { id = "go_badge", name = "고순신 뱃지", type = ItemType.Artifact, grade = "A", icon = IconKind.Artifact, color = new Color(0.1f, 0.35f, 0.85f), maxStack = 1, value = 300,
                              stats = new EquipStats { finalPower = 1, attack = 2f }, model = "Equipment/GoBadge@hips",
                              description = "옷 왼쪽 가슴에 콕 붙이는 금테 뱃지. 웃는 파란 고래 얼굴이 새겨져 있다. 고래바다왕국 수군이 용맹한 상대에게 건네는 표식. 코인 위력 +1." });
            Add(new ItemDef { id = "whale_mapae", name = "고래 마패", type = ItemType.Artifact, grade = "S", icon = IconKind.Artifact, color = new Color(0.6f, 0.4f, 0.18f), maxStack = 1, value = 600,
                              stats = new EquipStats { evadePower = 2, moveSpeed = 0.1f, health = 20 }, model = "Equipment/WhaleMapae@hips",
                              description = "고래 무늬가 돋을새김된 둥근 놋쇠 마패. 고래바다왕국 어느 바다에서든 이것만 보이면 길을 비켜 준다고 한다. 허리에 매달면 발걸음이 가벼워진다." });
            // ── 황제오리 이야기(하프프 ↔ 천상국 동맹 제안 — Story/QueenStory · Story/EmperorDuckStory, 아이콘 render_item_icons.py)
            Add(new ItemDef { id = "queen_letter", name = "여왕의 친서", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.4f, 0.6f, 1f), maxStack = 1, value = 0,
                description = "하프물범 여왕 하프리나가 천상국 황제에게 보내는 친서. 하프물범 얼굴이 찍힌 파란 밀랍으로 봉해져 있다. 천상국에 동맹을 청하는 내용이라고." });
            Add(new ItemDef { id = "emperor_reply", name = "황제의 답신", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.7f, 0.88f, 1f), maxStack = 1, value = 0,
                description = "천상국 황제오리 뇌황이 하프리나 여왕에게 보내는 하늘색 두루마리. 번개 금 봉인이 찍혀 있다. 동맹은 붙잡힌 고래들이 바다로 돌아간 뒤에 논하겠다는 내용. 구래성 알현실의 여왕에게 전하자." });
            Add(new ItemDef { id = "thunder_plume", name = "뇌황의 흰 깃", type = ItemType.Artifact, grade = "S", icon = IconKind.Artifact, color = new Color(0.95f, 0.95f, 1f), maxStack = 1, value = 700,
                stats = new EquipStats { finalPower = 1, attack = 3f, moveSpeed = 0.05f },
                description = "「뇌정의 시련」을 견딘 자에게 황제오리가 직접 뽑아 주는 흰 눈썹 깃. 금 고리에 하늘빛 번개 무늬가 어려 있다. 지니면 코인 위력 +1 · 공격력 +3." });
            // ── 황제오리 보상·드랍(blender/build_emperor_rewards.py — 금관·망토 3D 모양 · 아이콘, 재료 아이콘은 render_item_icons.py)
            Add(new ItemDef { id = "thunder_crystal", name = "뇌운 결정", type = ItemType.Material, grade = "A", icon = IconKind.Shard, color = new Color(0.55f, 0.75f, 1f), maxStack = 30, value = 120,
                description = "황제오리의 먹구름이 걷힐 때 땅에 떨어지는 하늘빛 결정. 손에 쥐면 찌릿찌릿하다. 대장장이에게 가져가면 번개를 담은 무기를 벼릴 수 있다." });
            Add(new ItemDef { id = "trident_shard", name = "금빛 삼지창 조각", type = ItemType.Material, grade = "S", icon = IconKind.Artifact, color = new Color(1f, 0.8f, 0.3f), maxStack = 5, value = 450,
                description = "황제오리의 삼지창 끝에서 떨어져 나온 금빛 조각. 아직도 번개가 깃들어 있다. 「뇌정 스파크 검」의 심이 된다." });
            Add(new ItemDef { id = "thunder_crown", name = "뇌황의 작은 금관", type = ItemType.Armor, slot = EquipSlot.Head, grade = "S", icon = IconKind.Artifact, color = new Color(1f, 0.78f, 0.3f), maxStack = 1, value = 800,
                              stats = new EquipStats { finalPower = 1, health = 20, guard = 0.05f }, model = "Equipment/ThunderCrown", attachBone = "head",
                              description = "황제오리가 \"짐의 어린 시절 금관이오리\" 하며 내어 준 작은 금관. 가운데 장식에 작은 번개가 새겨져 있고 하늘빛 보석이 박혀 있다. 코인 위력 +1." });
            Add(new ItemDef { id = "minmi_wings", name = "민미 날개", type = ItemType.Artifact, grade = "S", icon = IconKind.Artifact, color = new Color(0.86f, 0.93f, 1f), maxStack = 1, value = 0,
                              stats = new EquipStats { moveSpeed = 0.05f, evadePower = 1 }, model = "Equipment/MinmiWings@hips",
                              description = "베타 테스트를 끝까지 마친 민미에게 세 나라가 함께 보낸 선물. 하프의 털실 · 오리의 깃 · 고래의 물방울 빛으로 엮은 하얀 날개. 장신구 칸에 끼우면 V 로 하늘을 날 수 있다(Space 위로 · Ctrl 아래로 · Shift 빨리 · V 내려앉기)." });
            Add(new ItemDef { id = "storm_cape", name = "폭풍 망토", type = ItemType.Armor, slot = EquipSlot.Chest, grade = "S", icon = IconKind.Artifact, color = new Color(0.12f, 0.18f, 0.5f), maxStack = 1, value = 950,
                              stats = new EquipStats { health = 50, damageReduction = 0.12f, moveSpeed = 0.06f }, model = "Equipment/StormCape@hips",
                              description = "천상국 황실의 짙은 남색 망토. 흰 담비털 깃과 등의 금 번개 자수가 빛난다. 삼국의 맹약을 이룬 자에게 황제오리가 손수 둘러 준다. 바람을 타듯 발걸음이 가볍다." });
            Add(new ItemDef { id = "sword_thunder", name = "뇌정 스파크 검", type = ItemType.Weapon, grade = "S", icon = IconKind.Sword, color = new Color(1f, 0.85f, 0.25f), damageMultiplier = 1.6f, hue = 0.14f, maxStack = 1, value = 720,
                              stats = new EquipStats { finalPower = 1 },
                              description = "금빛 삼지창 조각을 심으로 뇌운 결정을 녹여 벼린 스파크 검. 노란 번개빛 칼날이 지지직거린다. 공격력 +60% · 코인 위력 +1." });
            // ── 레인보우 딸기 전설(왕궁 도서관 — Story/LibrarianStory · World/LegendBook · Story/RainbowLegend)
            Add(new ItemDef { id = "legend_book", name = "전설의 책", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.86f, 0.62f, 0.95f), maxStack = 5, value = 0,
                description = "왕궁 도서관에서 찾은 「레인보우 딸기의 전설」 한 권. 무지개빛 금박 제목이 은은히 빛난다. 다섯 권을 모아 하프물범 사서에게 돌려주자." });
            Add(new ItemDef { id = "rainbow_clue", name = "레인보우 딸기 단서", type = ItemType.Key, icon = IconKind.Key, color = new Color(1f, 0.55f, 0.7f), maxStack = 1, value = 0,
                description = "전설의 책 다섯 권 사이에 끼워져 있던 낡은 바다 지도. 오리 · 하프 · 고래가 손을 모은 그림 아래에 '세 친구가 처음 만난 바다'라는 글씨와 일곱 빛깔 점 하나가 찍혀 있다." });
            // ── 고래 석방 · 서릿발 장군 · 삼국 동맹(Story/QueenStory · JailerStory · FrostGeneralStory · EmperorDuckStory)
            Add(new ItemDef { id = "release_order", name = "고래 석방 명령서", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.45f, 0.75f, 1f), maxStack = 1, value = 0,
                description = "하프리나 여왕의 옥새가 찍힌 명령서. \"구래성 지하에 붙잡힌 고래족을 모두 바다로 돌려보내라.\" 지하 노역장의 간수에게 전하자." });
            Add(new ItemDef { id = "frost_key", name = "서릿발 열쇠", type = ItemType.Key, icon = IconKind.Key, color = new Color(0.7f, 0.92f, 1f), maxStack = 1, value = 0,
                description = "서릿발 장군이 목에 걸고 다니던 얼음 열쇠. 노역장 감방의 쇠창살이 모두 이 열쇠 하나로 열린다. 손이 시릴 만큼 차갑다." });
            Add(new ItemDef { id = "alliance_pact", name = "삼국 동맹 서약서", type = ItemType.Key, icon = IconKind.Key, color = new Color(1f, 0.86f, 0.45f), maxStack = 1, value = 0,
                description = "황제오리 콰과광의 번개 봉인과 고래국 임금님의 물방울 도장이 나란히 찍힌 금테 서약서. 하프리나 여왕의 옥새만 찍으면 세 나라가 다시 친구가 된다." });
            Add(new ItemDef { id = "frost_shard", name = "서릿발 조각", type = ItemType.Material, grade = "A", icon = IconKind.Shard, color = new Color(0.62f, 0.9f, 1f), maxStack = 30, value = 140,
                description = "서릿발 장군의 얼음 창에서 깨져 나온 조각. 한여름에도 녹지 않는다. 대장장이에게 가져가면 얼음을 담은 칼날을 벼릴 수 있다." });
            Add(new ItemDef { id = "sword_rime", name = "서릿발 스파크 검", type = ItemType.Weapon, grade = "A", icon = IconKind.Sword, color = new Color(0.55f, 0.85f, 1f), damageMultiplier = 1.45f, hue = 0.52f, maxStack = 1, value = 520,
                              stats = new EquipStats { guard = 0.04f },
                              description = "서릿발 조각을 녹여 벼린 스파크 검. 하늘빛 칼날 둘레로 하얀 서리가 피어오른다. 공격력 +45% · 방어 +4%." });
            // ── 집에서 찾은 장비(blender/build_home_gear.py — 3D 모양·아이콘)
            Add(new ItemDef { id = "robe_blanket", name = "이불 로브", type = ItemType.Armor, slot = EquipSlot.Chest, grade = "A", icon = IconKind.Artifact, color = new Color(0.66f, 0.6f, 0.85f), maxStack = 1, value = 150,
                              stats = new EquipStats { health = 25, damageReduction = 0.08f }, model = "Equipment/Robe_Body@hips|Equipment/Robe_Hood@head",
                              description = "누빔 이불을 통째로 두른 로브. 두건까지 폭 덮으면 웬만한 공격은 푹신하게 받아낸다." });
            Add(new ItemDef { id = "shield_tissue", name = "각티슈 방패", type = ItemType.Artifact, grade = "B", icon = IconKind.Artifact, color = new Color(0.95f, 0.6f, 0.68f), maxStack = 1, value = 90,
                              stats = new EquipStats { guard = 0.15f }, model = "Equipment/TissueShield@arm.L",
                              description = "왼팔에 끼우는 꽃무늬 각티슈 상자. 막을 때 피해를 더 줄여 준다. 급할 땐 한 장 뽑아 쓴다." });
            Add(new ItemDef { id = "cap_sleep", name = "솜털 밀집모자", type = ItemType.Armor, slot = EquipSlot.Head, grade = "C", icon = IconKind.Artifact, color = new Color(0.86f, 0.72f, 0.42f), maxStack = 1, value = 60,
                              stats = new EquipStats { evadePower = 2 }, model = "Equipment/StrawHat@head",
                              description = "꼭지 둘레에 솜털 뭉치를 빙 둘러 단 밀짚모자. 가볍고 바람이 잘 통해 구를 때 몸이 날렵해진다." });
            Add(new ItemDef { id = "pants_pajama", name = "수면 바지", type = ItemType.Armor, slot = EquipSlot.Legs, grade = "B", icon = IconKind.Artifact, color = new Color(0.42f, 0.62f, 0.9f), maxStack = 1, value = 80,
                              stats = new EquipStats { health = 15, evadePower = 1 }, model = "Equipment/PajamaShorts@hips",
                              description = "하늘색 체크무늬 잠옷 반바지. 허리 고무줄이 넉넉해서 움직이기 편하다." });
            Add(new ItemDef { id = "slippers_fuzzy", name = "토끼 털 슬리퍼", type = ItemType.Armor, slot = EquipSlot.Feet, grade = "B", icon = IconKind.Artifact, color = new Color(0.97f, 0.96f, 0.95f), maxStack = 1, value = 80,
                              stats = new EquipStats { moveSpeed = 0.1f, evadePower = 1 }, model = "Equipment/Slipper_L@leg.L|Equipment/Slipper_R@leg.R",
                              description = "긴 귀가 쫑긋한 하얀 토끼털 실내화. 깡총거리듯 가볍게 빨리 걷게 된다." });
            // ── 자원
            Add(new ItemDef { id = "peanut_piece", name = "땅콩빵 조각", type = ItemType.Material, icon = IconKind.Peanut, color = new Color(0.95f, 0.88f, 0.66f), maxStack = 99, value = 6,
                              description = "땅콩빵을 부수면 나오는 말랑한 조각. 산꼭대기에 많다. 하프물범이 아주 좋아한다(가까이에서 F 로 건네 길들이기)." });
        }
    }
}
