// Add Cross Fitting: connects two collinear MEP curves (the main run) and two branches with a cross.

using System;

using Grasshopper.Kernel;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public class AddCrossFitting : AddFittingComponent
{
  public override Guid ComponentGuid => new Guid("2C87F5A9-B613-4E28-97D4-E05B3F71C846");

  protected override string IconTag => "X";

  public AddCrossFitting()
    : base("Add Cross Fitting", "Cross", "Connects two collinear MEP curves (main run) and two branches with a cross fitting")
  {
  }

  private static readonly string[] elementNames = new string[] { "Element A", "Element B", "Branch A", "Branch B" };

  protected override string[] ElementInputNames => AddCrossFitting.elementNames;

  protected override ParamDefinition[] Inputs => AddCrossFitting.inputs;

  protected override ParamDefinition[] Outputs => AddCrossFitting.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddCrossFitting()
  {
    try
    {
      DebugLog.Write("AddCrossFitting .cctor: start");
      inputs = BuildInputs(AddCrossFitting.elementNames, new string[]
      {
        "First MEP curve of the main run (collinear with Element B)",
        "Second MEP curve of the main run (collinear with Element A)",
        "First branch MEP curve",
        "Second branch MEP curve",
      });
      outputs = BuildOutputs("Created cross fitting");
      DebugLog.Write("AddCrossFitting .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddCrossFitting .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors)
  {
    return doc.Create.NewCrossFitting(connectors[0], connectors[1], connectors[2], connectors[3]);
  }
}
