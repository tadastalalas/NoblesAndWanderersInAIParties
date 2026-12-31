using System; using System.IO; using System.Linq; using System.Reflection; using HarmonyLib; using WanderersInParties.Behaviors;
static class Program {
  public static ContractService Contracts => WanderersInPartiesBehavior.Instance.Contracts;
  public static readonly string GameDlls = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(x => x.Key == "GameDlls").Value;
  static int Main(string[] a) {
    AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name; var l = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == n); if (l != null) return l; var p = GameDlls + n + ".dll"; return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
    return Tests.Run(a); }
}
