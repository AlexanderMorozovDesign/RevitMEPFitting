using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

using Grasshopper.Kernel;

namespace RevitMEPFittingLoader;

// Companion loader for RevitMEPFitting.gha.
//
// Problem it solves: Revit 2026 loads add-ins (including Rhino.Inside.Revit) into
// isolated AssemblyLoadContexts. When Grasshopper scans user libraries, the
// RhinoInside.Revit.* assemblies are not resolvable from the default load context,
// so Assembly.GetTypes() on RevitMEPFitting.gha throws and Grasshopper silently skips
// the whole plugin (it does not even record a loading exception).
//
// This loader depends only on Grasshopper, so it always loads. Deployed as
// "!RevitMEPFittingLoader.gha" it sorts before RevitMEPFitting.gha in the library scan,
// and its PriorityLoad registers an AssemblyResolve handler that:
//   1) returns an already-loaded RhinoInside.Revit.* assembly from whatever load
//      context Rhino.Inside.Revit lives in (keeps type identity consistent), or
//   2) as a fallback, loads it from the Rhino.Inside.Revit install folder (R8 layout
//      first, then legacy flat layout) - only when running inside Revit.
//
// Progress is logged to %TEMP%\RevitMEPFittingLoader.log.
public class LoaderPriority : GH_AssemblyPriority
{
  private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "RevitMEPFittingLoader.log");

  private static void Log(string message)
  {
    try
    {
      File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + Environment.NewLine);
    }
    catch
    {
    }
  }

  public override GH_LoadingInstruction PriorityLoad()
  {
    Log("=== PriorityLoad: registering RhinoInside.Revit.* resolver ===");
    AppDomain.CurrentDomain.AssemblyResolve += ResolveRhinoInside;
    return GH_LoadingInstruction.Proceed;
  }

  private static Assembly ResolveRhinoInside(object sender, ResolveEventArgs args)
  {
    string name;
    try { name = new AssemblyName(args.Name).Name; } catch { return null; }
    if (name == null || !name.StartsWith("RhinoInside.Revit", StringComparison.OrdinalIgnoreCase))
      return null;
    // Satellite resource lookups are expected to fail; don't spam the log or the disk.
    if (name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
      return null;

    // 1) Already loaded somewhere? AppDomain.GetAssemblies() sees all load contexts.
    //    Prefer the copy living in the same ALC as the Grasshopper plugins (= ours),
    //    so type identity matches Rhino.Inside.Revit's own components.
    AssemblyLoadContext ourAlc = null;
    try { ourAlc = AssemblyLoadContext.GetLoadContext(typeof(LoaderPriority).Assembly); } catch { }

    Assembly anyMatch = null;
    foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
    {
      string simple;
      try { simple = asm.GetName().Name; } catch { continue; }
      if (!name.Equals(simple, StringComparison.OrdinalIgnoreCase))
        continue;
      anyMatch = anyMatch ?? asm;
      try
      {
        if (ourAlc != null && ReferenceEquals(AssemblyLoadContext.GetLoadContext(asm), ourAlc))
        {
          Log("resolve " + name + " -> already loaded (our ALC '" + ourAlc.Name + "')");
          return asm;
        }
      }
      catch
      {
      }
    }
    if (anyMatch != null)
    {
      string alc;
      try { alc = AssemblyLoadContext.GetLoadContext(anyMatch)?.Name ?? "?"; } catch { alc = "?"; }
      Log("resolve " + name + " -> already loaded (ALC '" + alc + "')");
      return anyMatch;
    }

    // 2) Not loaded yet: probe the Rhino.Inside.Revit install folders, but only when
    //    we are actually running inside Revit.
    bool insideRevit = AppDomain.CurrentDomain.GetAssemblies().Any(a =>
    {
      try { return string.Equals(a.GetName().Name, "RevitAPI", StringComparison.OrdinalIgnoreCase); }
      catch { return false; }
    });
    if (!insideRevit)
    {
      Log("resolve " + name + " -> not inside Revit, giving up");
      return null;
    }

    foreach (string dir in CandidateDirs())
    {
      foreach (string ext in new string[] { ".gha", ".dll" })
      {
        string path = Path.Combine(dir, name + ext);
        if (!File.Exists(path))
          continue;
        try
        {
          // Load into the same ALC that hosts the Grasshopper plugins (ours), not the
          // default one: when Grasshopper later loads the same file itself, the ALC
          // path cache returns this same instance and no duplicate copy appears.
          Assembly asm = ourAlc != null
            ? ourAlc.LoadFromAssemblyPath(path)
            : Assembly.LoadFrom(path);
          Log("resolve " + name + " -> loaded " + path + " into ALC '" + (ourAlc?.Name ?? "Default") + "'");
          return asm;
        }
        catch (Exception ex)
        {
          Log("resolve " + name + " -> load " + path + " FAILED: " + ex.Message);
        }
      }
    }

    Log("resolve " + name + " -> NOT FOUND anywhere");
    return null;
  }

  private static IEnumerable<string> CandidateDirs()
  {
    string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    for (int year = 2030; year >= 2024; --year)
    {
      string y = year.ToString();
      yield return Path.Combine(programData, "Autodesk", "Revit", "Addins", y, "RhinoInside.Revit", "R8");
      yield return Path.Combine(programData, "Autodesk", "Revit", "Addins", y, "RhinoInside.Revit");
      yield return Path.Combine(appData, "Autodesk", "Revit", "Addins", y, "RhinoInside.Revit", "R8");
      yield return Path.Combine(appData, "Autodesk", "Revit", "Addins", y, "RhinoInside.Revit");
    }
  }
}
