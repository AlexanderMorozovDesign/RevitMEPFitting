// Add Union Fitting: joins two collinear MEP curves of the same size with a union/coupling.

using System;

using Grasshopper.Kernel;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public class AddUnionFitting : AddFittingComponent
{
  public override Guid ComponentGuid => new Guid("8A52C6D4-17E9-4B36-95F8-3E70D1B24C59");

  protected override string IconTag => "U";

  public AddUnionFitting()
    : base("Add Union Fitting", "Union", "Joins two collinear MEP curves of the same size with a union (coupling) fitting")
  {
  }

  private static readonly string[] elementNames = new string[] { "Element A", "Element B" };

  protected override string[] ElementInputNames => AddUnionFitting.elementNames;

  protected override ParamDefinition[] Inputs => AddUnionFitting.inputs;

  protected override ParamDefinition[] Outputs => AddUnionFitting.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddUnionFitting()
  {
    try
    {
      DebugLog.Write("AddUnionFitting .cctor: start");
      inputs = BuildInputs(AddUnionFitting.elementNames, new string[]
      {
        "First MEP curve (pipe, duct, cable tray or conduit)",
        "Second MEP curve (pipe, duct, cable tray or conduit)",
      });
      outputs = BuildOutputs("Created union fitting");
      DebugLog.Write("AddUnionFitting .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddUnionFitting .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors)
  {
    return doc.Create.NewUnionFitting(connectors[0], connectors[1]);
  }
}
