// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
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

    // Top-origin image bounds sampled on the lower, uncropped film, not the wall.
    // Only score stationary views. Leave the transit between framings empty.
    static Patch Prop(string text,float x0,float y0,float x1,float y1) =>
        new(MarketMemoryKind.CampItem,text,x0,y0,x1,y1);
    static readonly Patch[] Campsite = {
        Prop("모닥불",.603f,.42f,.683f,.618f), Prop("장작",.75f,.49f,.866f,.608f),
        Prop("텐트",.17f,.29f,.28f,.49f), Prop("고기",.423f,.766f,.609f,.836f),
        Prop("캠핑 테이블",.216f,.655f,.42f,.78f), Prop("전구",.44f,.155f,.56f,.228f)
    };
    static readonly Patch[] Grill = {
        Prop("고기",.36f,.446f,.62f,.56f), Prop("캠핑 테이블",.14f,.264f,.319f,.387f),
        Prop("장작",.745f,.07f,.867f,.193f), Prop("모닥불",.61f,.065f,.67f,.175f)
    };
    static readonly Patch[] Firewood = {
        Prop("모닥불",.394f,.447f,.487f,.635f), Prop("장작",.548f,.514f,.656f,.637f),
        Prop("캠핑 의자",.67f,.42f,.742f,.604f), Prop("캠핑 테이블",.02f,.745f,.216f,.834f)
    };
    static readonly Patch[] FamilySite = {
        Prop("모닥불",.238f,.525f,.308f,.664f), Prop("장작",.374f,.57f,.465f,.672f),
        Prop("캠핑 의자",.511f,.493f,.556f,.64f), Prop("텐트",.17f,.417f,.232f,.533f)
    };
    static readonly Patch[] Neighbours = {
        Prop("모닥불",.143f,.55f,.202f,.68f), Prop("장작",.233f,.596f,.349f,.701f),
        Prop("캠핑 의자",.031f,.52f,.093f,.655f), Prop("전구",.055f,.219f,.175f,.26f)
    };
    static readonly Patch[] NightSky = {
        Prop("별자리",.342f,.01f,.566f,.201f), Prop("연기",.422f,.645f,.475f,.848f)
    };
    static readonly Patch[] CampPhone = { Prop("휴대폰",.403f,.29f,.58f,.959f) };
    static readonly Patch[] TableView = {
        Prop("고기",.496f,.599f,.673f,.678f), Prop("모닥불",.685f,.236f,.757f,.39f),
        Prop("장작",.839f,.335f,.95f,.459f), Prop("캠핑 테이블",.297f,.43f,.477f,.565f),
        Prop("보냉백",.034f,.643f,.144f,.899f)
    };
    static readonly Patch[] SideTable = {
        Prop("고기",.608f,.538f,.804f,.606f), Prop("모닥불",.836f,.212f,.917f,.347f),
        Prop("캠핑 테이블",.43f,.364f,.583f,.49f), Prop("보냉백",.19f,.539f,.286f,.789f)
    };
    static readonly Patch[] LowGrill = {
        Prop("고기",.397f,.464f,.583f,.55f), Prop("모닥불",.584f,.107f,.657f,.248f),
        Prop("장작",.717f,.206f,.82f,.305f), Prop("캠핑 테이블",.205f,.325f,.389f,.44f)
    };
    static readonly Patch[] Friends = {
        Prop("텐트",.621f,.392f,.681f,.562f), Prop("캠핑 테이블",.573f,.781f,.743f,.886f),
        Prop("전구",.427f,.199f,.542f,.27f)
    };
    static readonly Patch[] TentTable = {
        Prop("텐트",.644f,.288f,.745f,.613f), Prop("캠핑 테이블",.402f,.494f,.553f,.599f)
    };
    static readonly Patch[] BurntGrill = {
        Prop("탄 고기",.359f,.383f,.62f,.521f), Prop("불판",.275f,.541f,.679f,.637f),
        Prop("장작",.762f,.025f,.883f,.149f)
    };
    static readonly Patch[] Charcoal = {
        Prop("탄 고기",.182f,.421f,.832f,.615f), Prop("불판",.163f,.652f,.811f,.831f)
    };
    static readonly Patch[] BurntTable = {
        Prop("탄 고기",.419f,.512f,.576f,.57f), Prop("모닥불",.597f,.113f,.653f,.217f),
        Prop("장작",.712f,.168f,.828f,.275f), Prop("캠핑 테이블",.186f,.348f,.357f,.443f)
    };

    // Film only. These boxes are in the rendered lower image (top-left origin),
    // never the upper artwork or the side gutters. Keep the intervals inside
    // stable framings; the storyboard uses the original A/B patches above.
    static MarketMemory ParkingMovie(float t, Vector2 point)
    {
        // O-4: the SUV and the cat first enter during a whip pan. Follow the
        // second pan, measured at frames 65, 72 and 82 of the 96-frame clip.
        if (!float.IsFinite(t) || t < .46f || t > 1f) return default;
        float pan = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.676f,.85f,t));
        float x = Mathf.Lerp(.754f,.576f,pan);
        float y = Mathf.Lerp(.679f,.629f,pan);
        if (Rect.MinMaxRect(x-.032f,y-.047f,x+.032f,y+.05f).Contains(point))
            return CatNear[0].memory;
        if (Rect.MinMaxRect(x-.208f,.46f,x+.255f,.527f).Contains(point) ||
            Rect.MinMaxRect(x-.016f,.321f,x+.209f,.46f).Contains(point))
            return new MarketMemory("자동차",MarketMemoryKind.ParkedCar);
        return default;
    }

    // Fill empty regions only. An explicit JSON track, including a deliberately
    // empty key, and all pre-existing non-parking landmarks take precedence.
    static MarketMemory MarketDetail(string cut, float t, Vector2 point)
    {
        bool At(float x0,float y0,float x1,float y1) => Rect.MinMaxRect(x0,y0,x1,y1).Contains(point);
        switch (cut)
        {
            case "S0-1" when t >= .63f && t <= .99f:
            case "S0-2" when t >= .01f && t <= .31f:
                if (At(.636f,.658f,.674f,.777f)) return new MarketMemory("생수병",MarketMemoryKind.WaterBottle);
                break;
            case "S1-3" when t >= .17f && t <= .98f:
                if (At(.502f,.091f,.571f,.14f)) return new MarketMemory("시계",MarketMemoryKind.Clock);
                break;
            case "M5-3" when t >= .45f && t <= .85f:
                // Pink rabbit just to the right of the bear, behind the cat.
                float x = Mathf.Lerp(.651f,.694f,Mathf.InverseLerp(.52f,.82f,t));
                if (At(x-.026f,.306f,x+.026f,.449f)) return new MarketMemory("토끼 인형",MarketMemoryKind.Rabbit);
                break;
            case "M6-1" when t >= .51f && t <= .88f:
                if (At(.46f,.265f,.642f,.504f)) return new MarketMemory("냉장고",MarketMemoryKind.Chiller);
                break;
            case "K3-1c" when t >= .47f && t <= .603f:
            case "K3-1c" when t >= .94f && t <= .99f:
                // Two stationary passages separated by a look out of the car.
                if (At(.284f,.133f,.458f,.296f)) return new MarketMemory("양배추",MarketMemoryKind.Cabbage);
                if (At(.32f,.493f,.662f,.663f)) return new MarketMemory("종이 쇼핑백",MarketMemoryKind.ShoppingBag);
                break;
        }
        return default;
    }

    static MarketMemory CampDetail(string cut, float t, Vector2 point)
    {
        bool At(float x0,float y0,float x1,float y1) => Rect.MinMaxRect(x0,y0,x1,y1).Contains(point);
        MarketMemory Item(string label) => new(label,MarketMemoryKind.CampItem);
        switch (cut)
        {
            case "C0-1" when t >= .245f && t <= .98f:
            case "C0-2" when t >= .015f && t <= .26f:
                if (At(.43f,.281f,.502f,.328f)) return Item("접시");
                if (At(.528f,.248f,.562f,.307f)) return Item("종이컵");
                if (At(.282f,.21f,.356f,.264f)) return Item("상추");
                break;
            case "C0-2" when t >= .74f && t <= .98f:
                if (At(.137f,.078f,.323f,.19f)) return Item("타프");
                if (At(.326f,.224f,.358f,.291f)) return Item("랜턴");
                break;
            case "C1c-2" when t >= .02f && t <= .98f:
                if (At(.725f,.164f,.963f,.458f)) return Item("소나무");
                break;
            case "C3-1" when t >= .02f && t <= .98f:
                if (At(.117f,.221f,.159f,.303f)) return Item("랜턴");
                break;
            case "C5-1i" or "C5-1m" or "C5-1s" when t >= .26f && t <= .98f:
                // Use a diagonal band along the tongs to avoid the phone/hand.
                if (point.x >= .678f && point.x <= .911f &&
                    Mathf.Abs(point.y - (.339f + (point.x-.678f)*1.15f)) < .036f) return Item("집게");
                if (At(.327f,.143f,.403f,.197f)) return Item("상추");
                break;
            case "T-3" when t >= .015f && t <= .22f:
                if (At(.441f,.36f,.502f,.402f)) return Item("접시");
                if (At(.533f,.334f,.561f,.39f)) return Item("종이컵");
                if (At(.306f,.297f,.384f,.345f)) return Item("상추");
                break;
            case "T-3" when t >= .445f && t <= .58f:
                if (At(.561f,.367f,.655f,.448f)) return Item("타프");
                break;
        }
        return default;
    }

    internal static MarketMemory CampHit(string cut,float t,Vector2 uv,bool movie)
    {
        if(!float.IsFinite(t)||t<0 || t>1)return default;
        if(movie) t=ThoughtObjectTracks.ReviewProgress(cut,t);
        Patch[] view = cut switch
        {
            "C0-1" => t>=(movie ? .24f : .70f)?Grill:null,
            "C0-2" => t<=.28f?Grill:t>=.72f?Campsite:null,
            "C1-1" or "C1b-1" => t<=.25f?Campsite:t>=.79f?Firewood:null,
            "C1c-1" => t<=.26f?Campsite:t>=.74f?FamilySite:null,
            "C1c-1r" => t<=.24f?FamilySite:t>=.78f?Campsite:null,
            "C1c-2" => Neighbours, "C3-1" => Firewood,
            "C2-1" or "CA-6" => t<=.26f?Campsite:t>=.76f?TableView:null,
            "C2b-1" or "C6a-1" => t<=.22f?Campsite:t>=.8f?Friends:null,
            "C4-1" => t<=.24f?Campsite:t>=.76f?NightSky:null,
            "C4-1r" => t<=.24f?NightSky:t>=.76f?Campsite:null,
            "C4-2" => NightSky,
            "CA-4" or "C5-1" or "C5-1m" or "C5-1s" or "C5-1i" => t<=.25f?Campsite:t>=.75f?CampPhone:null,
            "CA-4r" => t<=.25f?CampPhone:t>=.75f?Campsite:null,
            "CA-5" => t<=.23f?Campsite:t>=.8f?SideTable:null,
            "CA-5r" => t<=.2f?SideTable:t>=.8f?Campsite:null,
            "CA-6r" => t<=.2f?TableView:t>=.8f?Campsite:null,
            "CA-7" => t<=.23f?Campsite:t>=.8f?LowGrill:null,
            "CA-7r" => t<=.2f?LowGrill:t>=.8f?Campsite:null,
            "C6b-1" or "C6c-1" => t<=.09f?Campsite:t>=.88f?TentTable:null,
            "T-1" or "T-1b" or "T-1c" => t>=.78f?BurntGrill:null,
            "T-2" => Charcoal,
            "T-3" => t<=.22f?BurntTable:null,
            _ => null
        };
        var point=new Vector2(uv.x,1f-uv.y);
        if(view!=null)
            foreach(var patch in view)if(patch.bounds.Contains(point))return patch.memory;
        return movie ? CampDetail(cut,t,point) : default;
    }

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

    internal static MarketMemory Hit(string cut,bool end,Vector2 imageUv,bool includeArrival = false)
    {
        var views=Views(cut,includeArrival);
        var patches=end ? views.end : views.start;
        if (patches==null) return default;
        var topOrigin=new Vector2(imageUv.x,1-imageUv.y);
        foreach (var patch in patches)
            if (patch.bounds.Contains(topOrigin)) return patch.memory;
        return default;
    }
}
}
