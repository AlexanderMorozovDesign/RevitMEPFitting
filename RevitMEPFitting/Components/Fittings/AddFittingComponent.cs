// Shared base for the fitting components (elbow / tee / cross / transition / union).
//
// Every fitting component takes 2..4 MEP curves (pipes, ducts, cable trays, conduits),
// finds their free end connectors closest to the common junction and asks the Revit
// document to create the corresponding fitting family instance between them.
//
// Element tracking: the previously created fitting occupies the connectors, so on
// reconstruction it is deleted first (freeing the ends) and a new fitting is created.

using System;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;

using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting;

public abstract class AddFittingComponent : ElementTrackerComponent
{
  protected const string _fitting_ = "Fitting";

  protected AddFittingComponent(string name, string nickname, string description)
    : base(name, nickname, description, "RevitMEP", "Fittings")
  {
  }

  public override GH_Exposure Exposure => GH_Exposure.secondary;

  // Names of the MEP curve inputs, in the order expected by CreateFitting.
  protected abstract string[] ElementInputNames { get; }

  protected abstract ARDB.FamilyInstance CreateFitting(ARDB.Document doc, ARDB.Connector[] connectors);

  // Helpers for the concrete classes' static constructors: GH_Component reads the
  // Inputs/Outputs properties from its own constructor, so the ParamDefinition arrays
  // must be static (ready before any instance exists) - same pattern as the RevitRebar
  // example project.
  protected static ParamDefinition[] BuildInputs(string[] names, string[] descriptions)
  {
    ParamDefinition[] definitions = new ParamDefinition[names.Length];
    for (int i = 0; i < names.Length; ++i)
    {
      definitions[i] = new ParamDefinition(new Param_GenericObject
      {
        Name = names[i],
        NickName = ((char) ('A' + i)).ToString(),
        Description = descriptions[i],
        Access = GH_ParamAccess.item,
      });
    }
    return definitions;
  }

  protected static ParamDefinition[] BuildOutputs(string description)
  {
    return new ParamDefinition[]
    {
      new ParamDefinition(new RhinoInside.Revit.GH.Parameters.Element
      {
        Name = _fitting_,
        NickName = "F",
        Description = description,
      }),
    };
  }

  protected override void TrySolveInstance(IGH_DataAccess DA)
  {
    RhinoInside.Revit.GH.Types.Document doc;
    if (!RhinoInside.Revit.GH.Parameters.Document.TryGetDocumentOrCurrent(this, DA, "Document", out doc) || !doc.IsValid)
      return;

    this.ReconstructElement<ARDB.FamilyInstance>(doc.Value, _fitting_, fitting =>
    {
      string[] names = this.ElementInputNames;
      ARDB.MEPCurve[] curves = new ARDB.MEPCurve[names.Length];
      for (int i = 0; i < names.Length; ++i)
      {
        if (!this.Params.TryGetData(DA, names[i], out curves[i], x => x.IsValidObject))
          return null;
        if (curves[i] == null)
        {
          this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Input '{names[i]}' must be an MEP curve (pipe, duct, cable tray or conduit).");
          return null;
        }
      }

      // The tracked fitting (if any) occupies the connectors - remove it first so the
      // ends become free again, then create the new fitting from scratch.
      if (fitting != null && fitting.IsValidObject)
      {
        try
        {
          doc.Value.Delete(fitting.Id);
          doc.Value.Regenerate();
        }
        catch
        {
        }
        fitting = null;
      }

      ARDB.Connector[] connectors = new ARDB.Connector[curves.Length];
      if (!MEPUtils.TryGetClosestFreeConnectors(curves[0], curves[1], out connectors[0], out connectors[1]))
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No free end connectors found on the first two elements.");
        return null;
      }

      ARDB.XYZ junction = (connectors[0].Origin + connectors[1].Origin) * 0.5;
      for (int i = 2; i < curves.Length; ++i)
      {
        connectors[i] = MEPUtils.GetClosestFreeConnector(curves[i], junction);
        if (connectors[i] == null)
        {
          this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"No free end connector found on input '{names[i]}'.");
          return null;
        }
      }

      try
      {
        fitting = this.CreateFitting(doc.Value, connectors);
        fitting?.Document.Regenerate();
      }
      catch (Exception ex)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Fitting creation failed: {ex.Message}");
        return null;
      }

      if (fitting == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Revit did not create the fitting (check element routing preferences and connector positions).");
        return null;
      }

      DA.SetData(_fitting_, fitting);
      return fitting;
    });
  }
}
