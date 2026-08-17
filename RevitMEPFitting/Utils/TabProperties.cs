using Autodesk.Revit.DB;
using Grasshopper;
using Grasshopper.Kernel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

#nullable disable
namespace RevitMEPFitting.Utils;

// Diagnostics: writes plugin load progress to %TEMP%\RevitMEPFitting.log.
// Cheap and silent - useful when the plugin does not show up in Grasshopper.
internal static class DebugLog
{
  private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "RevitMEPFitting.log");

  public static void Write(string message)
  {
    try
    {
      File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine);
    }
    catch
    {
    }
  }
}

public class TabProperties : GH_AssemblyPriority
{
  public override GH_LoadingInstruction PriorityLoad()
  {
    DebugLog.Write("PriorityLoad: start");
    try
    {
      this.EnsureDependencyLoaded("RhinoInside.Revit.GH", "RhinoInside.Revit.GH.gha");
      AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(this.AssemblyResolveHandler);
      GH_ComponentServer componentServer = Instances.ComponentServer;
      // "RevitMEP" is the Grasshopper tab (category) the components register under.
      componentServer.AddCategoryShortName("RevitMEP", "RMEP");
      componentServer.AddCategorySymbolName("RevitMEP", 'M');
      DebugLog.Write("PriorityLoad: done");
      return (GH_LoadingInstruction) 0;
    }
    catch (Exception ex)
    {
      DebugLog.Write("PriorityLoad: EXCEPTION " + ex);
      return (GH_LoadingInstruction) 0;
    }
  }

  private Assembly AssemblyResolveHandler(object sender, ResolveEventArgs args)
  {
    string assemblyName = new AssemblyName(args.Name).Name + ".dll";
    Assembly executingAssembly = Assembly.GetExecutingAssembly();
    string name = ((IEnumerable<string>) executingAssembly.GetManifestResourceNames()).FirstOrDefault<string>((Func<string, bool>) (rn => rn.EndsWith(assemblyName, StringComparison.OrdinalIgnoreCase)));
    if (name == null)
      return (Assembly) null;
    using (Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(name))
    {
      if (manifestResourceStream == null)
        return (Assembly) null;
      try
      {
        string str = Path.Combine(Path.GetTempPath(), assemblyName);
        using (FileStream destination = new FileStream(str, FileMode.Create, FileAccess.Write))
          manifestResourceStream.CopyTo((Stream) destination);
        return Assembly.LoadFrom(str);
      }
      catch
      {
        manifestResourceStream.Position = 0L;
        byte[] numArray = new byte[manifestResourceStream.Length];
        manifestResourceStream.Read(numArray, 0, numArray.Length);
        return Assembly.Load(numArray);
      }
    }
  }

  private void EnsureDependencyLoaded(string pluginName, string ghaFileName)
  {
    if (((IEnumerable<Assembly>) AppDomain.CurrentDomain.GetAssemblies()).Any<Assembly>((Func<Assembly, bool>) (a => a.GetName().Name.Equals(pluginName, StringComparison.OrdinalIgnoreCase))))
      return;

    // Resolve the running Revit's year from the already-loaded RevitAPI assembly,
    // and probe both the current (ProgramData\...\Addins\<year>\...) and legacy
    // (AppData\...\<year>\...) Rhino.Inside.Revit install layouts, R8\ subfolder first.
    string revitVersion = TabProperties.GetRevitVersionYear() ?? "2026";
    string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    string[] candidates = new string[4]
    {
      Path.Combine(programData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", "R8", ghaFileName),
      Path.Combine(programData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", ghaFileName),
      Path.Combine(appData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", "R8", ghaFileName),
      Path.Combine(appData, "Autodesk", "Revit", "Addins", revitVersion, "RhinoInside.Revit", ghaFileName)
    };
    string str = candidates.FirstOrDefault<string>((Func<string, bool>) File.Exists);
    if (str == null)
      return;
    try
    {
      Assembly.LoadFrom(str);
    }
    catch (Exception)
    {
    }
  }

  private static string GetRevitVersionYear()
  {
    try
    {
      int major = typeof (Document).Assembly.GetName().Version.Major;
      return (2000 + major).ToString();
    }
    catch
    {
      return null;
    }
  }
}
