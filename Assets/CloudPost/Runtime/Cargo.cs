namespace CK.CloudPost
{
    internal static class Cargo
    {
        public const int Count = 4096, PageSize = 16;
        public const int Pages = Count / PageSize;
        public static readonly string[] Keys = BuildKeys();
        static string[] BuildKeys()
        {
            var keys = new string[Count];
            for (int i = 0; i < Count; i++) keys[i] = $"post{i / 64:00}/item{i:0000}";
            return keys;
        }

        static readonly string[] names = (
            "蜂蜜 冰晶 海图 薄荷 蓝线 指南针 苹果 羽毛 葡萄 齿轮 礼盒 面包 橘子 梨 蘑菇 玉米 " +
            "铜铃 朱槿 风车 纸飞机 日记 风筝 贝壳 帆船 花茶 蛋糕 脆饼 牛奶 奶酪 樱桃 南瓜 茶壶 " +
            "怀表 提灯 星星 放大镜 万能钥匙 望远镜 地球仪 船锚 毛线 草帽 手套 围巾 毛巾 雨靴 皮包 晴雨伞 " +
            "草莓钻 薄荷钻 金矿 石头 珊瑚 珍珠 蓝药水 皇冠 雏菊 郁金香 玫瑰 树叶 松果 麦穗 松树 竹子 " +
            "怕黑的灯泡 昨天的晴天 雷公休假 雨靴鸡 赖床闹钟 飞天甜甜圈 上班黄瓜 暴躁卷纸 快乐左袜 忧伤右袜 怕晒的太阳 一罐顺风 船长鸭 离家出走的书 出差金鱼 锥桶先生 " +
            "蹦迪吐司 芝士星球 害羞香蕉 困盆栽 蟹邮差 鲸鱼茶壶 熊猫包 企鹅冰棍 万人迷磁铁 遛弯云 竹蜻蜓帽 有气的豆 离家存钱罐 冰淇淋火山 蜗牛房车 琴师胡萝卜 " +
            "笑口煎蛋 夜店菠萝 轮滑鸡腿 雨后彩虹 蘑菇侦探 中暑雪人 乘凉沙丁鱼 被窝小猪 暴走球鞋 蘑菇蛋糕 快递热狗 博士牛油果 太空蛋糕 氢气绵羊 罐装星星 招财手套 " +
            "考拉杯 半桶月亮 躺平水壶 得意土豆 飞天信箱 试飞员 倒霉饼干 加班打字机 墨镜柠檬 草莓骑手 马桶塞国王 牛奶幽灵 掌心龙卷风 过冬仙人掌 龟速快递 章鱼大厨").Split(' ');

        static readonly string[] englishNames = (
            "Honey|Ice|Chart|Mint|Thread|Compass|Apple|Feather|Grapes|Gear|Gift|Bread|Orange|Pear|Mushroom|Corn|" +
            "Bell|Hibiscus|Pinwheel|Paper Jet|Diary|Kite|Shell|Boat|Tea|Cake|Cookie|Milk|Cheese|Cherry|Pumpkin|Teapot|" +
            "Watch|Lantern|Star|Lens|Master Key|Spyglass|Globe|Anchor|Yarn|Sun Hat|Gloves|Scarf|Towel|Boots|Bag|Umbrella|" +
            "Berry Gem|Mint Gem|Gold|Rock|Coral|Pearl|Potion|Crown|Daisy|Tulip|Rose|Leaf|Pine Cone|Wheat|Pine|Bamboo|" +
            "Shy Bulb|Old Sunlight|Lazy Storm|Boot Chick|Sleepy Alarm|Sky Donut|Desk Pickle|Angry Roll|Happy Sock|Sad Sock|Pale Sun|Canned Wind|Capt. Duck|Lost Book|Jet Fish|Mr. Cone|" +
            "Disco Toast|Cheese Moon|Shy Banana|Sleepy Plant|Mail Crab|Whale Pot|Panda Bag|Ice Penguin|Magnet|Cloud Walker|Copter Hat|Fizzy Bean|Piggy Bank|Ice Volcano|Snail Van|Piano Carrot|" +
            "Happy Egg|Disco Pineapple|Skater Leg|Rainbow|Cap Detective|Hot Snowman|Cool Sardine|Cozy Pig|Wild Shoes|Shroom Cake|Fast Hot Dog|Dr. Avocado|Space Cake|Sky Sheep|Jar of Stars|Lucky Mitt|" +
            "Koala Cup|Half Moon|Lazy Kettle|Proud Spud|Sky Mailbox|Test Pilot|Unlucky Cookie|Typewriter|Cool Lemon|Berry Rider|King Plunger|Milk Ghost|Tiny Twister|Warm Cactus|Mail Turtle|Chef Octopus").Split('|');

        public static string Name(int i,bool english)
        {
            var table=english?englishNames:names;
            if (i < 128) return table[i];
            return table[i % 128] + " + " + table[(i + 3 * (i / 128)) % 128];
        }

        public static readonly (string island,string port,string request,string note,string receipt,string reply)[] Orders =
        {
            ("灯塔岛","Beacon Isle","灯塔怕黑，天黑前请送到！","Our lighthouse fears the dark. Hurry!","灯塔改上白班了。","The lighthouse now works days."),
            ("失物招领处","Lost & Found","寄件人忘了自己丢了啥。","We lost our list of lost things.","连快递员也被认领了。","Someone claimed the courier too."),
            ("气象局","Weather Bureau","请轻放，明天的天气还没定。","Handle with care. Forecast pending!","风签收了。局长的帽子呢？","The wind signed and took my hat."),
            ("慢递公司","Snail Mail","特急件！明年之前务必送到。","Urgent! Deliver by next year.","完了，提前了十一个月！","Oops. Eleven months early!"),
            ("雪人旅馆","Snowman Inn","请走冷链，前台有点化了。","Keep cool. Reception is melting.","雪人退房了，留下一杯水。","Our guest left a glass of water."),
            ("早餐星球","Planet Brunch","请问包装纸也可以吃吗？","Is the wrapping edible too?","着陆成功。地面很好吃。","Landed. The ground is delicious."),
            ("国王浴室","Royal Tub","鸭子说这是陛下的御用物资。","The duck says these are royal goods.","鸭子登基了。","The duck is now king."),
            ("月亮维修站","Moon Repairs","月亮缺了一块，拿点啥补补？","Send anything to patch the moon!","补好了，老鼠也上来了。","Fixed it. Now we have mice.")
        };
    }
}
