using Grasshopper.Kernel;
using System;
using System.Drawing;

#nullable disable
namespace RevitMEPFitting;

public class RevitMEPFittingInfo : GH_AssemblyInfo
{
  public override string Name => "RevitMEPFitting";

  public override Bitmap Icon => (Bitmap) null;

  public override string Description => "Grasshopper components for creating Revit MEP pipes, ducts and fittings via Rhino.Inside.Revit";

  public override Guid Id => new Guid("7E4A2C19-5B8D-4F36-9A1C-D2E80B64F7A3");

  public override string AuthorName => "AlexM";

  public override string AuthorContact => "";

  public override string AssemblyVersion
  {
    get => ((object) this).GetType().Assembly.GetName().Version.ToString();
  }
}
