// Add Elbow Fitting: connects two MEP curves meeting at a corner with an elbow.

using System;

using Grasshopper.Kernel;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public class AddElbowFitting : AddFittingComponent
{
  public override Guid ComponentGuid => new Guid("5B19D3C8-E742-4F60-A92B-8C1F7E35D604");

  protected override string IconTag => "E";

  public AddElbowFitting()
    : base("Add Elbow Fitting", "Elbow", "Connects two MEP curves (pipes/ducts) with an elbow fitting at their closest free ends")
  {
  }

  private static readonly string[] elementNames = new string[] { "Element A", "Element B" };

  protected override string[] ElementInputNames => AddElbowFitting.elementNames;

  protected override ParamDefinition[] Inputs => AddElbowFitting.inputs;

  protected override ParamDefinition[] Outputs => AddElbowFitting.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddElbowFitting()
  {
    try
    {
      DebugLog.Write("AddElbowFitting .cctor: start");
      inputs = BuildInputs(AddElbowFitting.elementNames, new string[]
      {
        "First MEP curve (pipe, duct, cable tray or conduit)",
        "Second MEP curve (pipe, duct, cable tray or conduit)",
      });
      outputs = BuildOutputs("Created elbow fitting");
      DebugLog.Write("AddElbowFitting .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddElbowFitting .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors)
  {
    return doc.Create.NewElbowFitting(connectors[0], connectors[1]);
  }
}
