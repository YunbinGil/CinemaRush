namespace CinemaRush.Data
{
    // 아이템·메뉴 범주의 enum 모음. 분량이 길어지면 범주별로 DefineXxx.cs를 새로 만든다.

    /// <summary>손에 들 수 있는 아이템의 종류. 필요할 때 값을 추가한다.</summary>
    public enum ItemKind
    {
        Cup,
        Lid,
        Container,
        Sauce,
        Food,
        Beverage,
        Popcorn,
        Receipt,
        /// <summary>무전기, 온도계처럼 없어지면 안 되는 도구. 버리거나 트레이에 올려 내보낼 수 없다.</summary>
        Tool,
        /// <summary>어린이용 시트. 복도 보관함에만 꽂고 버릴 수 없다.</summary>
        Sheet,
        /// <summary>손님이 두고 간 물건.</summary>
        LostItem,
        /// <summary>소다타워에 갈아 끼우는 시럽 상자와 탄산통. 무거워서 두 손이 다 비어야 들고, 던지거나 버리지 못한다.</summary>
        Refill,
    }

    /// <summary>갈아 끼우는 통의 종류.</summary>
    public enum RefillType
    {
        Cola,
        Cider,
        ZeroCola,
        Orange,
        Grape,
        Gas,
    }

    /// <summary>메뉴 카테고리 (game-design 4.1).</summary>
    public enum MenuCategory
    {
        Popcorn,
        /// <summary>컵에 담는 탄산. 소다타워가 켜져 있어야 내줄 수 있다.</summary>
        Drink,
        Snack,
        /// <summary>냉장고에서 꺼내는 병 음료(PET, 맥주).</summary>
        BottledDrink,
    }

    /// <summary>메뉴 해금 단계 (game-design 4.1: 기본 / 1차~6차 확장).</summary>
    public enum UnlockTier
    {
        Basic,
        Tier1,
        Tier2,
        Tier3,
        Tier4,
        Tier5,
        Tier6,
    }
}
