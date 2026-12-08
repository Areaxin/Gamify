namespace Gamify.Api.PlayStation;

internal sealed record CatalogGame(string Id, string Title, bool HasPs4Version, string? CoOpMode, string GenreTags, string Style,
    string CoverImageUrl)
{
    internal string[] Platforms => HasPs4Version ? ["PS4", "PS5"] : ["PS5"];
    internal string[] Genres { get; } = GenreTags.Split(' ');
}

internal static class PlayStationCatalog
{
    private static string SteamCover(int appId) => $"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/header.jpg";

    internal static IReadOnlyList<CatalogGame> Games { get; } =
    [
        new("split-fiction", "Split Fiction", false, "local and online", "two-player-story platform-adventure puzzle-platformer", "Dviese įveiksite kliūtis ir išbandysite vis kitokias mechanikas, keliaudami per fantastikos ir mokslinės fantastikos pasaulius.", SteamCover(2001120)),
        new("it-takes-two", "It Takes Two", true, "local and online", "two-player-story platform-adventure puzzle-platformer", "Dviem žaidėjams skirtoje istorijoje kartu spręsite galvosūkius ir įveiksite platformų lygius.", SteamCover(1426210)),
        new("a-way-out", "A Way Out", true, "local and online", "two-player-story", "Dviese planuosite pabėgimą iš kalėjimo ir derinsite veiksmus žaisdami padalytame ekrane.", SteamCover(1222700)),
        new("unravel-two", "Unravel Two", true, "local", "puzzle-platformer cooperative-puzzle", "Dviese valdysite siūlu sujungtus veikėjus ir kartu spręsite platformų galvosūkius.", SteamCover(1225570)),
        new("sackboy", "Sackboy: A Big Adventure", true, "local and online", "platform-adventure puzzle-platformer", "Spalvinguose 3D lygiuose įveiksite platformų kliūtis, o dalyje jų veiksmus derinsite pagal muzikos ritmą.", SteamCover(1599660)),
        new("overcooked", "Overcooked! All You Can Eat", true, "local and online", "cooperative-party time-management", "Virtuvėje dalysitės užduotimis ir ruošite užsakymus spaudžiant laikui.", SteamCover(1243830)),
        new("moving-out-2", "Moving Out 2", true, "local and online", "cooperative-party cooperative-puzzle", "Dviese gabensite baldus per kliūtis ir spręsite komiškus fizikos galvosūkius.", SteamCover(1641700)),
        new("rayman", "Rayman Legends", true, "local", "puzzle-platformer platform-adventure", "Greito tempo 2D platformų lygiuose galėsite žaisti prie vienos konsolės, taip pat išbandyti muzikinius lygius.", SteamCover(242550)),
        new("lego-star-wars", "LEGO Star Wars: The Skywalker Saga", true, "local", "platform-adventure cooperative-puzzle", "Padalytame ekrane kartu tyrinėsite pasaulius, kovosite ir spręsite galvosūkius.", SteamCover(920210)),
        new("human-fall-flat", "Human: Fall Flat", true, "local and online", "cooperative-puzzle puzzle-platformer", "Dviese spręsite atvirus fizikos galvosūkius, kuriuose kliūtis galima įveikti įvairiais būdais.", SteamCover(477160)),
        new("we-were-here", "We Were Here Forever", true, "online", "cooperative-puzzle", "Pabėgimo kambariuose matysite skirtingas užuominas, todėl dviese turėsite tiksliai susikalbėti.", SteamCover(1341290)),
        new("portal-knights", "Portal Knights", true, "local and online", "building-survival fantasy-action-rpg", "Tyrinėsite fantastinius pasaulius, statysite, gaminsite įrangą ir kovosite.", SteamCover(374040)),
        new("stardew-valley", "Stardew Valley", true, "local and online", "farming-life-sim building-survival", "Savo tempu auginsite ūkį, kursite daiktus ir tyrinėsite apylinkes.", SteamCover(413150)),
        new("minecraft", "Minecraft", true, "local and online", "building-survival", "Kartu statysite, tyrinėsite ir išgyvensite pasaulyje, kurį patys galite keisti.", "https://image.api.playstation.com/vulcan/ap/rnd/202407/0401/670c294ded3baf4fa11068db2ec6758c63f7daeb266a35a1.png"),
        new("minecraft-dungeons", "Minecraft Dungeons", true, "local and online", "loot-action-rpg fantasy-action-rpg", "Kartu įveiksite požemius, išbandysite skirtingus ginklus ir rinksite grobį.", SteamCover(1672970)),
        new("diablo-iv", "Diablo IV", true, "local and online", "loot-action-rpg fantasy-action-rpg", "Tamsiame fantastiniame pasaulyje kartu kovosite požemiuose, rinksite grobį ir tobulinsite veikėjus.", SteamCover(2344520)),
        new("baldurs-gate-3", "Baldur's Gate 3", false, "local and online", "turn-based-rpg tactical-strategy", "Pasakojimo eigą keisite savo sprendimais, o kovose derinsite visos grupės veiksmus ėjimais.", SteamCover(1086940)),
        new("elden-ring", "Elden Ring", true, "online", "soulslike fantasy-action-rpg open-world-adventure", "Atvirame fantastiniame pasaulyje tyrinėsite, kursite veikėjo kovos stilių ir stosite prieš sudėtingus bosus.", SteamCover(1245620)),
        new("helldivers-2", "Helldivers 2", false, "online", "cooperative-shooter action-shooter", "Komandoje vykdysite taktines mokslinės fantastikos misijas ir derinsite šaudymą, įrangą bei paramą.", SteamCover(553850)),
        new("deep-rock", "Deep Rock Galactic", true, "online", "cooperative-shooter loot-shooter", "Skirtingų klasių komanda tyrinės urvus, kas išteklius ir ginsis nuo priešų.", SteamCover(548430)),
        new("borderlands-3", "Borderlands 3", true, "local and online", "loot-shooter action-shooter cooperative-shooter", "Kartu žaisite komišką mokslinės fantastikos kampaniją, rinksite ginklus ir derinsite veikėjų gebėjimus.", SteamCover(397540)),
        new("monster-hunter-world", "Monster Hunter: World", true, "online", "fantasy-action-rpg boss-combat", "Kartu medžiosite didelius monstrus, gaminsite įrangą ir mokysitės išnaudoti priešų silpnybes.", SteamCover(582010)),
        new("dead-by-daylight", "Dead by Daylight", true, "online", "multiplayer-horror survival-horror", "Vienas žaidėjas tampa žudiku, o kiti bendradarbiauja, kad išgyventų ir pabėgtų.", SteamCover(381210)),
        new("gran-turismo-7", "Gran Turismo 7", true, "local and online", "racing", "Lenktyniausite trasose, derinsite automobilių nustatymus ir plėsite jų kolekciją.", "https://image.api.playstation.com/vulcan/ap/rnd/202511/0707/303f5701426596a09891f9f33fa93e49ae522d5295b26dce.png"),
        new("hot-wheels-2", "Hot Wheels Unleashed 2: Turbocharged", true, "local and online", "racing", "Žaisliniais automobiliais lenktyniausite neįprastose trasose, taip pat galėsite varžytis padalytame ekrane.", SteamCover(2051120)),
        new("rocket-league", "Rocket League", true, "local and online", "sports", "Valdydami automobilius šokinėsite, mušite kamuolį ir derinsite veiksmus su komanda.", SteamCover(252950)),
        new("astro-bot", "Astro Bot", false, null, "platform-adventure", "Tyrinėsite spalvingus 3D lygius, rinksite paslėptus veikėjus ir išbandysite įvairias platformų mechanikas.", "https://image.api.playstation.com/vulcan/ap/rnd/202406/0500/8f15268257b878597757fcc5f2c9545840867bc71fc863b1.png"),
        new("ratchet-clank", "Ratchet & Clank: Rift Apart", false, null, "platform-adventure action-shooter", "Spalvingame 3D nuotykyje šokinėsite per kliūtis ir kovosite naudodami išradingus įtaisus.", SteamCover(1895880)),
        new("spyro", "Spyro Reignited Trilogy", true, null, "platform-adventure", "Tyrinėsite spalvingus 3D pasaulius, šokinėsite per kliūtis ir rinksite paslėptus daiktus.", SteamCover(996580)),
        new("god-of-war", "God of War Ragnarök", true, null, "story-action boss-combat", "Istorija paremtoje kelionėje per skandinavų mitologijos pasaulius laukia artimojo nuotolio kovos.", SteamCover(2322010)),
        new("horizon", "Horizon Forbidden West", true, null, "open-world-adventure story-action action-shooter", "Tyrinėsite atvirą mokslinės fantastikos pasaulį ir medžiosite mašinas taktiškai naudodami šaudomuosius ginklus.", SteamCover(2420110)),
        new("ghost-of-tsushima", "Ghost of Tsushima", true, "online", "open-world-adventure story-action", "Atvirame pasaulyje kovosite samurajaus kardu, o atskirame režime Legends galėsite žaisti komandoje.", SteamCover(2215430)),
        new("resident-evil-4", "Resident Evil 4", true, null, "survival-horror action-shooter", "Trečiojo asmens siaubo nuotykyje tyrinėsite aplinką, taupysite išteklius ir kovosite su priešais.", SteamCover(2050650)),
        new("alan-wake-2", "Alan Wake 2", false, null, "survival-horror story-action", "Psichologinio siaubo istorijoje tyrinėsite aplinką, aiškinsitės paslaptį ir kovosite dėl išlikimo.", "https://image.api.playstation.com/vulcan/ap/rnd/202305/2420/c3daf3037feb797d9e71b81618e3b5ff3ff1f9609db5a4a2.png"),
        new("slay-the-spire", "Slay the Spire", true, null, "deckbuilding tactical-strategy", "Kiekviename bandyme kursite naują kortų kaladę ir taktiškai kovosite ėjimais.", SteamCover(646570)),
        new("hades", "Hades", true, null, "action-roguelike boss-combat", "Greitose kovose išbandysite skirtingus dievų suteikiamus gebėjimus, o istorija tęsis po kiekvieno bandymo.", SteamCover(1145360)),
        new("gta-v", "Grand Theft Auto V", true, "online", "open-world-crime open-world-adventure", "Atvirame nusikaltimų pasaulyje laisvai vairuosite, vykdysite apiplėšimus ir galėsite žaisti atskirą GTA Online režimą.", SteamCover(271590)),
        new("red-dead-2", "Red Dead Redemption 2", true, "online", "open-world-crime open-world-adventure story-action", "Vakarų atvirame pasaulyje laukia nusikaltėlių istorija, susišaudymai ir atskiras Red Dead Online režimas.", SteamCover(1174180)),
        new("far-cry-5", "Far Cry 5", true, "online", "open-world-adventure action-shooter", "Atviro pasaulio pirmojo asmens šaudyklėje laisvai rinkitės, kaip užimti priešo bazes ir vykdyti kampanijos misijas.", SteamCover(552520)),
        new("modern-warfare-iii", "Call of Duty: Modern Warfare III", true, "online", "military-shooter action-shooter cooperative-shooter", "Greito tempo pirmojo asmens karinėje šaudyklėje yra daugelio žaidėjų kovos, kampanija ir komandinis zombių režimas.", "https://image.api.playstation.com/vulcan/ap/rnd/202308/1722/15f4ab1e0fe6a37609b164362a653c0e5bcee98a861d0f10.png"),
        new("doom-eternal", "DOOM Eternal", true, null, "action-shooter", "Greito tempo pirmojo asmens šaudyklės kampanijoje naudojate judėjimą ir keičiate ginklus, kad įveiktumėte demonus.", SteamCover(782330)),
        new("warframe", "Warframe", true, "online", "loot-shooter cooperative-shooter", "Mokslinės fantastikos šaudyklėje kartu vykdysite misijas, rinksite grobį bei tobulinsite ginklus ir veikėjus.", SteamCover(230410)),
        new("dark-souls-iii", "Dark Souls III", true, "online", "soulslike fantasy-action-rpg boss-combat", "Tamsios fantastikos veiksmo RPG laukia sudėtingi bosai, ištvermės valdymas ir įvairūs veikėjo kovos stiliai.", SteamCover(374320)),
        new("lies-of-p", "Lies of P", true, null, "soulslike boss-combat", "Sudėtingose artimojo nuotolio kovose svarbu laiku blokuoti smūgius, o ginklus galima komplektuoti iš dalių.", SteamCover(1627720)),
        new("sekiro", "Sekiro: Shadows Die Twice", true, null, "soulslike boss-combat story-action", "Vieno žaidėjo veiksmo nuotykyje kovos su bosais paremtos atmušimais, priešo laikysena ir tiksliu laiko parinkimu.", SteamCover(814380))
    ];
}
