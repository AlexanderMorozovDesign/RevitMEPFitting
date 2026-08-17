// Add Transition Fitting: connects two MEP curves of different size/shape with a transition.

using System;

using Grasshopper.Kernel;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public class AddTransitionFitting : AddFittingComponent
{
  public override Guid ComponentGuid => new Guid("6D34B8E1-59F7-4A02-8C65-1B9E2D48F073");

  protected override string IconTag => "TR";

  public AddTransitionFitting()
    : base("Add Transition Fitting", "Transition", "Connects two MEP curves of different size or shape with a transition fitting")
  {
  }

  private static readonly string[] elementNames = new string[] { "Element A", "Element B" };

  protected override string[] ElementInputNames => AddTransitionFitting.elementNames;

  protected override ParamDefinition[] Inputs => AddTransitionFitting.inputs;

  protected override ParamDefinition[] Outputs => AddTransitionFitting.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddTransitionFitting()
  {
    try
    {
      DebugLog.Write("AddTransitionFitting .cctor: start");
      inputs = BuildInputs(AddTransitionFitting.elementNames, new string[]
      {
        "First MEP curve (pipe, duct, cable tray or conduit)",
        "Second MEP curve (pipe, duct, cable tray or conduit)",
      });
      outputs = BuildOutputs("Created transition fitting");
      DebugLog.Write("AddTransitionFitting .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddTransitionFitting .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors)
  {
    return doc.Create.NewTransitionFitting(connectors[0], connectors[1]);
  }
}
