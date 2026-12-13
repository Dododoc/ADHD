using UnityEngine;

// The lower storyboard dissolves between two rendered views of each cut. Bounds are in the
// original, uncropped image, measured from its top left. Small foreground props get first pick.
internal static partial class MarketVideoLandmarks
{
    readonly struct Patch
    {
        internal readonly MarketMemory memory;
        internal readonly Rect bounds;
        internal Patch(MarketMemoryKind kind,string label,float left,float top,float right,float bottom)
        {
            memory = new MarketMemory(label,kind);
            bounds = Rect.MinMaxRect(left,top,right,bottom);
        }
    }

    static readonly Patch CartFront = new(MarketMemoryKind.Basket,"장바구니",.38f,.73f,.70f,1f);
    static readonly Patch Phone = new(MarketMemoryKind.Phone,"휴대폰",.406f,.28f,.593f,.98f);
    static readonly Patch MeatCase = new(MarketMemoryKind.Meat,"정육 코너",.08f,.44f,.91f,.67f);
    // The opening uses a tighter phone close-up than the later shots in the aisle.
    static readonly Patch CarPhone = new(MarketMemoryKind.Phone,"휴대폰",.35f,.16f,.64f,1f);
    static readonly Patch[] Reminder = { new(MarketMemoryKind.Phone,"아침 약 알림",.38f,.39f,.62f,.68f), CarPhone };
    static readonly Patch[] CarMemo = { new(MarketMemoryKind.Memo,"장보기 메모",.38f,.39f,.62f,.91f), CarPhone };
    static readonly Patch[] CatFar = { new(MarketMemoryKind.Cat,"주차장의 고양이",.545f,.90f,.612f,1f) };
    static readonly Patch[] CatNear = { new(MarketMemoryKind.Cat,"주차장의 고양이",.462f,.32f,.548f,.55f) };
    static readonly Patch[] Hub = {
        new(MarketMemoryKind.Sale,"행사표",.75f,.13f,.88f,.32f),
        new(MarketMemoryKind.Meat,"정육 코너",.285f,.365f,.64f,.48f),
        new(MarketMemoryKind.Bricks,"장난감 코너",.66f,.30f,.76f,.45f),CartFront
    };
    static readonly Patch[] Aisle = { CartFront };
    static readonly Patch[] Display = { MeatCase,CartFront };
    static readonly Patch[] Meat = { new(MarketMemoryKind.Meat,"고기",.08f,.18f,.91f,.88f) };
    static readonly Patch[] TwoPacks = { new(MarketMemoryKind.Meat,"고기",.04f,.44f,.95f,.84f),CartFront };
    static readonly Patch[] MeatInCart = { new(MarketMemoryKind.Meat,"고기",.38f,.52f,.64f,.74f),CartFront };
    static readonly Patch[] Memo = { new(MarketMemoryKind.Memo,"장보기 메모",.414f,.30f,.587f,.96f),Phone };
    static readonly Patch[] Lock = { new(MarketMemoryKind.Phone,"폰 진동… 누구지?",.408f,.29f,.591f,.97f) };
    static readonly Patch[] Handset = { Phone };
    static readonly Patch[] Conversation = { new(MarketMemoryKind.Chat,"팀플 단톡",.415f,.35f,.581f,.89f),Phone };
    static readonly Patch[] Gallery = { new(MarketMemoryKind.Photos,"사진첩",.417f,.36f,.580f,.88f),Phone };
    static readonly Patch[] CatPhoto = { new(MarketMemoryKind.Cat,"고양이 사진",.417f,.38f,.581f,.79f),Phone };
    static readonly Patch[] CampPhoto = { new(MarketMemoryKind.Photos,"캠핑 사진",.411f,.36f,.583f,.87f),Phone };
    static readonly Patch[] TinyPhone = { new(MarketMemoryKind.Photos,"캠핑 사진",.40f,.71f,.59f,1f) };
    static readonly Patch[] Samples = { new(MarketMemoryKind.Sample,"시식 코너",.35f,.48f,.63f,.85f) };
    static readonly Patch[] Pot = { new(MarketMemoryKind.Ramen,"시식 라면",.32f,.34f,.63f,.77f) };
    static readonly Patch[] Cup = { new(MarketMemoryKind.Sample,"시식 컵",.27f,.60f,.65f,1f) };
    static readonly Patch[] Pack = { new(MarketMemoryKind.Ramen,"라면",.46f,.27f,.78f,.66f),CartFront };
    static readonly Patch[] Toys = { new(MarketMemoryKind.Bricks,"블록 상자",.16f,.37f,.89f,.92f) };
    static readonly Patch[] ToyBox = { new(MarketMemoryKind.Bricks,"블록 상자",.20f,.19f,.80f,.98f) };
    static readonly Patch[] Plush = { new(MarketMemoryKind.Cat,"고양이 인형",.41f,.47f,.61f,.94f) };
    static readonly Patch[] PlushShelf = { new(MarketMemoryKind.Cat,"고양이 인형",.47f,.37f,.57f,.67f) };
    static readonly Patch[] SaleSign = { new(MarketMemoryKind.Sale,"행사표",.31f,.04f,.68f,.42f) };
    static readonly Patch[] Cooler = { new(MarketMemoryKind.CoolerBag,"보냉백 행사",.02f,.61f,.35f,.91f) };
    static readonly Patch[] BeerShelf = { new(MarketMemoryKind.Beer,"맥주",.23f,.35f,.66f,.59f) };
    static readonly Patch[] BeerCan = { new(MarketMemoryKind.Beer,"맥주",.52f,.25f,.75f,.95f) };
    static readonly Patch[] CounterFar = { new(MarketMemoryKind.Checkout,"계산대",.44f,.37f,.60f,.59f),CartFront };
    static readonly Patch[] Counter = { new(MarketMemoryKind.Checkout,"계산대",.41f,.55f,.62f,.81f),CartFront };
    static readonly Patch[] CheckoutBelt = { new(MarketMemoryKind.Checkout,"계산대",.41f,.57f,.61f,.99f) };
    static readonly Patch[] Cart = { new(MarketMemoryKind.Basket,"장바구니",.33f,.25f,.72f,.93f) };
    static readonly Patch[] CartOnly = { new(MarketMemoryKind.Basket,"장바구니",.15f,.02f,.85f,.97f) };
    static readonly Patch[] CartMeat = { new(MarketMemoryKind.Meat,"고기",.36f,.55f,.49f,.76f),CartOnly[0] };
    static readonly Patch[] CartMeal = { new(MarketMemoryKind.Ramen,"라면",.49f,.46f,.60f,.66f),CartMeat[0],CartOnly[0] };
    static readonly Patch[] CartBeer = { new(MarketMemoryKind.Beer,"맥주",.34f,.79f,.57f,.99f),CartMeat[0],CartOnly[0] };
    static readonly Patch[] SaleApproach = { new(MarketMemoryKind.Sale,"행사표",.35f,.08f,.61f,.43f) };

    static (Patch[] start,Patch[] end) Views(string cut,bool includeArrival) => cut switch
    {
        "O-3" when includeArrival => (Reminder,CarMemo), "O-4" when includeArrival => (CatFar,CatNear),
        "S0-1" => (Aisle,Memo), "S0-2" => (Memo,Aisle),
        "S1-1" => (Aisle,Hub), "S1-3" => (Hub,Hub),
        "MA-1" => (Hub,Display), "MA-2" => (Hub,Memo), "MA-2r" => (Memo,Hub),
        "MA-3" => (Hub,SaleApproach), "MA-5" => (Hub,Lock), "MA-5r" => (Lock,Hub),
        "MA-6" => (Hub,CatPhoto), "MA-6r" => (CatPhoto,Hub), "MA-8" => (Hub,null),
        "M1-1" => (Display,TwoPacks), "M1-1m" => (Display,Memo), "M1-1mr" => (Memo,Display),
        "M1-2" => (Meat,Meat), "M1-3" => (MeatInCart,MeatInCart),
        "M2-1" => (Display,Samples), "M2-1b" => (Pot,Cup), "M2-1c" => (Cup,Pot),
        "M2-2" => (Pot,Pack), "M3-1" => (Lock,Lock), "M3-2" => (Lock,Hub),
        "M3-1c" or "M3-1g" => (Conversation,Conversation),
        "M3-1s" or "M3-1n" => (Handset,Handset), "M4-1" or "M4-1g" => (Gallery,Gallery),
        "M3-1sp" => (Handset,Handset), "M4-1p" or "M4-1gp" or "M4-1t" or "M4-1gt" => (Gallery,Gallery),   // 12/9: 폰 그림을 허브 M4-1과 같은 렌즈(24)로 다시 그림 → 같은 폰 자리
        "M4-2" => (CampPhoto,TinyPhone), "M5-1" => (Hub,Toys), "M5-2" => (Toys,ToyBox),
        "M5-3" => (PlushShelf,Plush), "M6-1" => (SaleSign,Cooler), "M6-2" => (BeerShelf,BeerCan),
        "K0-1" => (Hub,Handset), "K1-1" => (CounterFar,Counter), "K2-1" => (Counter,Cart),
        "K2a-1" => (CartMeat,CartMeat), "K2b-1" => (CartMeal,CartMeal),
        "K2d-1" => (CartBeer,CartBeer), "K2g-1" => (CartOnly,CartOnly),
        "K3-1" => (Cart,CheckoutBelt),
        _ => (null,null)
    };

    // Authored foreground props occupy part of another object's rectangle (a memo fills
    // the phone screen). The enclosing object's effective area excludes its foreground.
    // Unrelated, partially overlapping boxes have no unique gaze target.
    struct VisiblePatch
    {
        internal MarketMemory Memory;
        Rect bounds;

        internal bool Include(MarketMemory incoming, Rect rect)
        {
            if (Memory.Text == null)
            {
                Memory = incoming;
                bounds = rect;
                return true;
            }
            if (Memory.Text == incoming.Text && Memory.Kind == incoming.Kind) return true;
            bool oldEnclosesNew = Encloses(bounds, rect);
            bool newEnclosesOld = Encloses(rect, bounds);
            if (oldEnclosesNew == newEnclosesOld) return false;
            if (oldEnclosesNew)
            {
                Memory = incoming;
                bounds = rect;
            }
            return true;
        }

        static bool Encloses(Rect outer, Rect inner) => outer.xMin <= inner.xMin &&
            outer.xMax >= inner.xMax && outer.yMin <= inner.yMin && outer.yMax >= inner.yMax;
    }

    internal static MarketMemory Hit(string cut,bool end,Vector2 imageUv,bool includeArrival = false, bool unique = false)
    {
        var views=Views(cut,includeArrival);
        var patches=end ? views.end : views.start;
        if (patches==null) return default;
        var topOrigin=new Vector2(imageUv.x,1-imageUv.y);
        var visible = new VisiblePatch();
        foreach (var patch in patches)
        {
            if (!patch.bounds.Contains(topOrigin)) continue;
            if (!unique) return patch.memory;
            if (!visible.Include(patch.memory, patch.bounds)) return default;
        }
        return visible.Memory;
    }
}

