// Add Tee Fitting: connects two collinear MEP curves (the main run) and a branch with a tee.

using System;

using Grasshopper.Kernel;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public class AddTeeFitting : AddFittingComponent
{
  public override Guid ComponentGuid => new Guid("9E60A4F2-3C81-4D57-B3E9-6F24A8C09D17");

  protected override string IconTag => "T";

  public AddTeeFitting()
    : base("Add Tee Fitting", "Tee", "Connects two collinear MEP curves (main run) and a branch with a tee fitting")
  {
  }

  private static readonly string[] elementNames = new string[] { "Element A", "Element B", "Branch" };

  protected override string[] ElementInputNames => AddTeeFitting.elementNames;

  protected override ParamDefinition[] Inputs => AddTeeFitting.inputs;

  protected override ParamDefinition[] Outputs => AddTeeFitting.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddTeeFitting()
  {
    try
    {
      DebugLog.Write("AddTeeFitting .cctor: start");
      inputs = BuildInputs(AddTeeFitting.elementNames, new string[]
      {
        "First MEP curve of the main run (collinear with Element B)",
        "Second MEP curve of the main run (collinear with Element A)",
        "Branch MEP curve",
      });
      outputs = BuildOutputs("Created tee fitting");
      DebugLog.Write("AddTeeFitting .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddTeeFitting .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors)
  {
    return doc.Create.NewTeeFitting(connectors[0], connectors[1], connectors[2]);
  }
}
