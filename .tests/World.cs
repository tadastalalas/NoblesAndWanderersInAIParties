using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Runtime.Serialization;
using HarmonyLib; using SandBox.CampaignBehaviors; using TaleWorlds.CampaignSystem; using TaleWorlds.CampaignSystem.CampaignBehaviors; using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.AdvancedStartOptions; using TaleWorlds.CampaignSystem.GameState; using TaleWorlds.CampaignSystem.Party; using TaleWorlds.CampaignSystem.Party.PartyComponents; using TaleWorlds.CampaignSystem.Roster; using TaleWorlds.CampaignSystem.Settlements; using TaleWorlds.CampaignSystem.Siege; using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core; using TaleWorlds.Library; using TaleWorlds.Localization; using TaleWorlds.ObjectSystem;
using WanderersInParties.Behaviors;

// A tiny campaign made of the real game objects.
static class World {
  public static Campaign C; public static Hero Player; public static Clan PlayerClan, AiClan; public static Hero AiLeader; public static Settlement Home, Other; public static MobileParty Main;
  public static List<string> Shown = new(); public static List<string> Notes = new(); public static List<string> MapNotices = new();
  static bool _once; static int _id;
  public static T Raw<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));
  public static void Set(object o, string name, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(name, BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly) ?? t.GetField("<"+name+">k__BackingField", BindingFlags.Instance|BindingFlags.NonPublic); if (f != null) { f.SetValue(o, v); return; } } throw new Exception("no field "+name+" in "+o.GetType()); }

  public static void Create(IDictionary<string, object> save = null) {
    if (!_once) { _once = true; var lm = typeof(TaleWorlds.ModuleManager.ModuleHelper).GetField("_loadedModules", BindingFlags.Static|BindingFlags.NonPublic); lm.SetValue(null, Activator.CreateInstance(lm.FieldType)); MBInformationManager.FiringQuickInformation += (s, a, b, c, d) => Shown.Add(s); MBInformationManager.OnAddMapNotice += d => MapNotices.Add(d.GetType().Name); InformationManager.DisplayMessageInternal += m => Shown.Add(m.Information); }
    Shown.Clear(); Notes.Clear(); MapNotices.Clear(); _id = 0;
    var game = Raw<Game>(); Set(game, "_gameModelManagers", new Dictionary<Type, GameModelsManager>()); Game._current = game; Set(game, "RandomGenerator", new MBFastRandom(7));
    var om = MBObjectManager.Init(); Set(game, "ObjectManager", om); om.RegisterType<SkillObject>("Skill", "Skills", 8u); om.RegisterType<CharacterAttribute>("CharacterAttribute", "CharacterAttributes", 9u); om.RegisterType<ItemObject>("Item", "Items", 4u); om.RegisterType<ItemCategory>("ItemCategory", "ItemCategories", 10u);
    var gsm = new GameStateManager(null, GameStateManager.GameStateManagerType.Game); gsm._gameStates.Add(Raw<MapState>()); GameStateManager._current = gsm; Set(game, "GameStateManager", gsm);
    C = new Campaign(CampaignGameMode.Campaign, new AdvancedStartOptionsData()); Campaign.Current = C; C.CampaignObjectManager.InitializeManagerObjectLists(); var gtm = new GameTextManager(); Set(game, "GameTextManager", gtm); GameTexts.Initialize(gtm); AccessTools.Method(typeof(Campaign), "OnRegisterTypes").Invoke(C, new object[] { om }); Set(game, "DefaultCharacterAttributes", new DefaultCharacterAttributes()); Set(game, "DefaultSkills", new DefaultSkills()); C.DefaultTraits = new TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultTraits(); C.DefaultPerks = new TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultPerks(); C.DefaultSkillEffects = new DefaultSkillEffects(); C.DefaultPersonalityTraitEffects = new TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultPersonalityTraitEffects(); C.AllPerks = om.GetObjectTypeList<TaleWorlds.CampaignSystem.CharacterDevelopment.PerkObject>(); C.EncyclopediaManager = new TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaManager();
    var models = typeof(Campaign).Assembly.GetTypes().Where(t => t.Name.StartsWith("Default") && t.Name.EndsWith("Model") && !t.IsAbstract && typeof(GameModel).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
      .Select(t => { try { return (GameModel)Activator.CreateInstance(t); } catch { return null; } }).Where(m => m != null).ToList();
    Set(C, "_gameModels", new GameModels(models));
    CampaignTime.Initialize();
    C.MapTimeTracker = new MapTimeTracker(CampaignTime.Years(1084) + CampaignTime.Days(30));
    C.CampaignEvents = new CampaignEvents(); C.CampaignEventDispatcher = new CampaignEventDispatcher(new CampaignEventReceiver[] { C.CampaignEvents, C.IssueManager });
    C.ConversationManager = Raw<ConversationManager>(); C.CampaignInformationManager = new CampaignInformationManager(); Busy(false);
    C.VisualTrackerManager = new VisualTrackerManager();
    PlayerClan = NewClan("player_faction", "Playerclan"); C.PlayerDefaultFaction = PlayerClan; AiClan = NewClan("clan_ai", "Aiclan");
    Player = NewHero("main_hero", "Player", Occupation.Lord); game.PlayerTroop = Player.CharacterObject; Player.Clan = PlayerClan; PlayerClan._leader = Player;
    AiLeader = NewHero("lord_ai", "Ailord", Occupation.Lord); AiLeader.Clan = AiClan; AiClan._leader = AiLeader;
    Home = NewTown("town_home", "Hometown"); Other = NewTown("town_other", "Othertown"); C._towns = new MBList<Town> { Home.Town, Other.Town }; C._castles = new MBList<Town>();
    Main = NewParty(PlayerClan, Player); C.MainParty = Main;
    var alley = new AlleyCampaignBehavior();
    var list = new List<CampaignBehaviorBase> { new ServiceRecordsBehavior(), new BattleRecordsBehavior(), new WanderersInPartiesBehavior(), new FollowPlayerBehavior(), alley, new CompanionRolesCampaignBehavior(), new CompanionDismissCampaignBehavior(), new HeroSpawnCampaignBehavior(), new ClanMemberRolesCampaignBehavior(), new PartyRolesCampaignBehavior(), new DefaultNotificationsCampaignBehavior(), new PartyConfigurationCampaignBehavior() };
    C._campaignBehaviorManager = new CampaignBehaviorManager(list); C.EncyclopediaManager.CreateEncyclopediaPages();
    foreach (var b in list) if (!(b is DefaultNotificationsCampaignBehavior)) b.RegisterEvents();
    CampaignEvents.CompanionRemoved.AddNonSerializedListener(list, (h, d) => AccessTools.Method(typeof(DefaultNotificationsCampaignBehavior), "OnCompanionRemoved").Invoke(C.GetCampaignBehavior<DefaultNotificationsCampaignBehavior>(), new object[] { h, d }));
    WanderersInParties.WanderersIntegration.RegisterListener("test", (k, h, c, r) => Notes.Add($"{k}/{r}/{h.Name}/{c?.Name}"));
  }
  public static Clan NewClan(string id, string name) { var c = new Clan(); c.StringId = id; c.Name = new TextObject(name); c.InformalName = c.Name; C.CampaignObjectManager.AddClan(c); return c; }
  public static Hero NewHero(string id, string name, Occupation occ, Settlement at = null) {
    var co = new CharacterObject(); co.StringId = id; Set(co, "_basicName", new TextObject(name));
    var h = new Hero(); h.StringId = id; h._characterObject = co; co._heroObject = h; h._name = new TextObject(name); h._firstName = h._name; h.Occupation = occ; h._birthDay = CampaignTime.Now - CampaignTime.Years(30); h._defaultAge = 30f;
    h._battleEquipment = new Equipment(); h._civilianEquipment = new Equipment(); h._stealthEquipment = new Equipment(); h._heroState = Hero.CharacterStates.Active; h._health = 100; h.HasMet_(); h.BornSettlement = Home;
    C.CampaignObjectManager.AddHero(h); h.SetSkillValue(DefaultSkills.OneHanded, 120); return h; }
  public static void Fresh() { Tick(); Notes.Clear(); Shown.Clear(); }
  static void HasMet_(this Hero h) { Set(h, "_hasMet", true); }
  public static Settlement NewTown(string id, string name) { var s = new Settlement(new TextObject(name), null, null); s.StringId = id; var t = new Town(); Set(t, "_isCastle", false); s.Town = t; Set(s, "SettlementComponent", t); Set(t, "_owner", s.Party); return s; }
  public static MobileParty NewParty(Clan clan, Hero leader, PartyComponent comp = null) {
    var p = new MobileParty(); p.StringId = "party_" + ++_id; p.IsActive = true;
    if (comp == null) { var l = Raw<LordPartyComponent>(); Set(l, "_leader", leader); Set(l, "Owner", clan.Leader ?? leader); comp = l; }
    Set(comp, "MobileParty", p); p._partyComponent = comp; p.UpdatePartyComponentFlags(); p.ActualClan = clan; C.CampaignObjectManager.AddMobileParty(p);
    p.MemberRoster.AddToCounts(leader.CharacterObject, 1); return p; }
  public static Hero Wanderer(string name, Clan clan, MobileParty inParty = null, Settlement at = null) {
    var h = NewHero("w_" + name.ToLower(), name, Occupation.Wanderer);
    if (clan != null) { h.CompanionOf = clan; CampaignEventDispatcher.Instance.OnNewCompanionAdded(h); }
    if (inParty != null) inParty.MemberRoster.AddToCounts(h.CharacterObject, 1); else if (at != null) h.StayingInSettlement = at;
    return h; }
  // A town of the clan that needs a governor, a man who could be one and is no fighter, a lord who needs nobody for his own party, and a lord's visit.
  public static void Fief(Clan clan, Settlement town) { town.Town._ownerClan = clan; clan._fiefsCache.Add(town.Town); }
  public static Hero Steward(string name, int skill, Settlement at) { var h = Wanderer(name, null, null, at); h.Level = 10; h.SetSkillValue(DefaultSkills.OneHanded, 10); h.SetSkillValue(DefaultSkills.Steward, skill); return h; }
  public static Hero AbleLord(Hero lord) { lord._gold = 100000; foreach (var s in new[] { DefaultSkills.Steward, DefaultSkills.Engineering, DefaultSkills.Medicine, DefaultSkills.Scouting }) lord.SetSkillValue(s, 250); return lord; }
  public static void Visit(Hero lord, MobileParty party, Settlement at) => AccessTools.Method(typeof(WanderersInPartiesBehavior), "TryHire").Invoke(WanderersInPartiesBehavior.Instance, new object[] { lord, party, at });
  public static Alley NewAlley(Hero leader, Settlement town, int thugs = 5) {
    var a = new Alley(town, "alley_1", new TextObject("Alley")); town.Alleys.Add(a); var r = TroopRoster.CreateDummyTroopRoster(); r.AddToCounts(leader.CharacterObject, 1);
    var thug = new CharacterObject { StringId = "thug" }; Set(thug, "_basicName", new TextObject("Thug")); r.AddToCounts(thug, thugs);
    a.SetOwner(Player); Alleys._playerOwnedCommonAreaData.Add((AlleyCampaignBehavior.PlayerAlleyData)Activator.CreateInstance(typeof(AlleyCampaignBehavior.PlayerAlleyData), BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic, null, new object[] { a, r }, null)); return a; }
  public static AlleyCampaignBehavior Alleys => C.GetCampaignBehavior<AlleyCampaignBehavior>();
  public static void Busy(bool on, Hero talksTo = null) { var cm = C.ConversationManager; cm.IsConversationInProgress = on; cm._conversationAgents = on && talksTo != null ? new List<IAgent> { new FakeAgent(talksTo.CharacterObject) } : new List<IAgent>(); }
  public static void Siege(MobileParty p, bool on) { if (!on) { p._besiegerCamp = null; return; } var camp = Raw<BesiegerCamp>(); Set(camp, "SiegeEvent", Raw<SiegeEvent>()); p._besiegerCamp = camp; }
  public static void Tick() { C.MapTimeTracker.Tick(1f); C.CampaignEvents.Tick(0.1f); }
  public static void Hours(int n) { for (int i = 0; i < n; i++) { C.MapTimeTracker.Tick(3600f); C.CampaignEvents.Tick(0.1f); WanderersInPartiesBehavior.Instance.OnHourlyTick(); C.CampaignEvents.Tick(0.1f); } }
  public static List<CampaignBehaviorBase> Ours() => ((CampaignBehaviorManager)C._campaignBehaviorManager)._campaignBehaviors.Where(b => b.GetType().Assembly == typeof(WanderersInPartiesBehavior).Assembly).ToList();
  // First load with the mod: new behaviors, the save knows nothing of them, then the real event of the game.
  public static void LoadWithoutOurData() {
    var m = (CampaignBehaviorManager)C._campaignBehaviorManager; var fresh = m._campaignBehaviors.ToList(); var store = new CampaignBehaviorDataStore();
    foreach (var b in Ours()) { C.CampaignEvents.RemoveListeners(b); var n = (CampaignBehaviorBase)Activator.CreateInstance(b.GetType()); store.LoadBehaviorData(n); n.RegisterEvents(); fresh[fresh.IndexOf(b)] = n; }
    m._campaignBehaviors = fresh; foreach (var n in Ours()) AccessTools.Method(n.GetType(), "OnGameLoaded")?.Invoke(n, new object[] { null }); WanderersInPartiesBehavior.Instance._tavernManagement.OnGameLoaded(null); }
  // Save and load with the game's own store: new behaviors, filled from the saved data, the old ones no longer listen.
  public static void SaveAndLoad() {
    C.CampaignEvents.OnBeforeSave(); var store = new CampaignBehaviorDataStore(); var old = C._campaignBehaviorManager; var list = ((CampaignBehaviorManager)old)._campaignBehaviors;
    var fresh = new List<CampaignBehaviorBase>(); foreach (var b in list) { if (!(b is WanderersInPartiesBehavior || b is ServiceRecordsBehavior || b is FollowPlayerBehavior || b is BattleRecordsBehavior)) { fresh.Add(b); continue; }
      store.SaveBehaviorData(b); foreach (var d in store._behaviorDict.Values) Set(d, "_isSaving", false); C.CampaignEvents.RemoveListeners(b); var n = (CampaignBehaviorBase)Activator.CreateInstance(b.GetType()); store.LoadBehaviorData(n); n.RegisterEvents(); fresh.Add(n); }
    ((CampaignBehaviorManager)old)._campaignBehaviors = fresh; WanderersInPartiesBehavior.Instance.OnGameLoaded(null); }
}
class FakeAgent : IAgent { public FakeAgent(CharacterObject c) { Character = c; } public BasicCharacterObject Character { get; } public AgentState State => AgentState.Active; public IMissionTeam Team => null; public IAgentOriginBase Origin => null; public float Age => 30f;
  public bool IsEnemyOf(IAgent a) => false; public bool IsFriendOf(IAgent a) => true; public bool IsActive() => true; public void SetAsConversationAgent(bool s) { } public void OnConversationStarted() { } }
