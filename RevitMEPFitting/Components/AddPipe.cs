// Add Pipe component.
//
// Creates (and tracks) an Autodesk.Revit.DB.Plumbing.Pipe from a straight Rhino curve,
// following the same ElementTrackerComponent pattern as the RevitRebar example project:
// re-running the definition updates the previously created pipe instead of duplicating it.

using System;
using System.Linq;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;

using Rhino.Geometry;

using RhinoInside.Revit.Convert.Geometry;
using RhinoInside.Revit.External.DB.Extensions;
using RhinoInside.Revit.GH.Components;

using RevitMEPFitting.Utils;

using ARDB = Autodesk.Revit.DB;
using ARDBP = Autodesk.Revit.DB.Plumbing;

#nullable disable
namespace RevitMEPFitting;

public class AddPipe : ElementTrackerComponent
{
  private const string _pipe_ = "Pipe";

  private static readonly ARDB.BuiltInParameter[] ExcludeUniqueProperties = new ARDB.BuiltInParameter[]
  {
    ARDB.BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM,
    ARDB.BuiltInParameter.ELEM_FAMILY_PARAM,
    ARDB.BuiltInParameter.ELEM_TYPE_PARAM,
    ARDB.BuiltInParameter.ALL_MODEL_MARK,
  };

  public override Guid ComponentGuid => new Guid("A3D51B27-91E4-4C08-B6F2-7C3E9A0D14B5");

  public override GH_Exposure Exposure => GH_Exposure.primary;

  protected override string IconTag => "P";

  public AddPipe()
    : base("Add Pipe", "Pipe", "Given a line-like curve, creates a Pipe in the active Revit document", "RevitMEP", "Elements")
  {
  }

  protected override ParamDefinition[] Inputs => AddPipe.inputs;

  protected override ParamDefinition[] Outputs => AddPipe.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddPipe()
  {
    // Built inside the static constructor (not field initializers) so that any
    // failure can be logged: a throwing field initializer would surface only as a
    // silent TypeInitializationException and Grasshopper would skip the component.
    try
    {
      DebugLog.Write("AddPipe .cctor: start");
      inputs = new ParamDefinition[]
      {
        new ParamDefinition(new Param_Curve
        {
          Name = "Curve",
          NickName = "C",
          Description = "Pipe axis (straight line; for a curved axis the end points are used)",
          Access = GH_ParamAccess.item,
        }),
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.ElementType
        {
          Name = "Type",
          NickName = "T",
          Description = "Pipe Type. Defaults to the first Pipe Type in the document",
          Access = GH_ParamAccess.item,
          Optional = true,
          SelectedBuiltInCategory = ARDB.BuiltInCategory.OST_PipeCurves,
        }),
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.ElementType
        {
          Name = "System Type",
          NickName = "S",
          Description = "Piping System Type. Defaults to the first Piping System Type in the document",
          Access = GH_ParamAccess.item,
          Optional = true,
          SelectedBuiltInCategory = ARDB.BuiltInCategory.OST_PipingSystem,
        }),
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.Level
        {
          Name = "Level",
          NickName = "L",
          Description = "Reference level. Defaults to the level nearest to the curve start point",
          Access = GH_ParamAccess.item,
          Optional = true,
        }),
        new ParamDefinition(new Param_Number
        {
          Name = "Diameter",
          NickName = "D",
          Description = "Pipe diameter in millimeters. Defaults to the type default",
          Access = GH_ParamAccess.item,
          Optional = true,
        }),
      };
      outputs = new ParamDefinition[]
      {
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.Element
        {
          Name = "Pipe",
          NickName = "P",
          Description = "Created Pipe element",
        }),
      };
      DebugLog.Write("AddPipe .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddPipe .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override void TrySolveInstance(IGH_DataAccess DA)
  {
    RhinoInside.Revit.GH.Types.Document doc;
    if (!RhinoInside.Revit.GH.Parameters.Document.TryGetDocumentOrCurrent(this, DA, "Document", out doc) || !doc.IsValid)
      return;

    this.ReconstructElement<ARDBP.Pipe>(doc.Value, _pipe_, pipe =>
    {
      Curve curve;
      if (!this.Params.TryGetData(DA, "Curve", out curve))
        return null;
      if (curve == null || !curve.IsValid)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve input is null or invalid.");
        return null;
      }
      if (!curve.IsLinear())
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Curve is not a straight line; the pipe is created between its end points.");

      ARDB.XYZ p0 = curve.PointAtStart.ToXYZ();
      ARDB.XYZ p1 = curve.PointAtEnd.ToXYZ();
      if (p0.DistanceTo(p1) < doc.Value.Application.ShortCurveTolerance)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve is too short to create a pipe.");
        return null;
      }

      ARDBP.PipeType pipeType;
      if (!this.Params.TryGetData(DA, "Type", out pipeType, x => x.IsValidObject))
        return null;
      if (pipeType == null)
        pipeType = MEPUtils.GetFirstElementOfClass<ARDBP.PipeType>(doc.Value);
      if (pipeType == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No Pipe Type found in the document.");
        return null;
      }

      ARDBP.PipingSystemType systemType;
      if (!this.Params.TryGetData(DA, "System Type", out systemType, x => x.IsValidObject))
        return null;
      if (systemType == null)
        systemType = MEPUtils.GetFirstElementOfClass<ARDBP.PipingSystemType>(doc.Value);
      if (systemType == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No Piping System Type found in the document.");
        return null;
      }

      ARDB.Level level;
      if (!this.Params.TryGetData(DA, "Level", out level, x => x.IsValidObject))
        return null;
      if (level == null)
        level = MEPUtils.GetNearestLevel(doc.Value, p0.Z);
      if (level == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No Level found in the document.");
        return null;
      }

      double? diameter;
      this.Params.TryGetData(DA, "Diameter", out diameter);

      try
      {
        pipe = this.Reconstruct(pipe, doc.Value, pipeType, systemType, level, p0, p1, diameter);
      }
      catch (Exception ex)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Pipe creation failed: {ex.Message}");
        return null;
      }

      DA.SetData(_pipe_, pipe);
      return pipe;
    });
  }

  private bool Reuse(
    ARDBP.Pipe pipe,
    ARDBP.PipeType pipeType,
    ARDBP.PipingSystemType systemType,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter)
  {
    if (pipe == null || !pipe.IsValidObject)
      return false;

    bool pinned = pipe.Pinned;
    try
    {
      pipe.Pinned = false;
      if (pipeType.Id != pipe.GetTypeId())
        pipe.ChangeTypeId(pipeType.Id);

      if (!(pipe.Location is ARDB.LocationCurve location))
        return false;
      location.Curve = ARDB.Line.CreateBound(p0, p1);

      MEPUtils.TrySetElementIdParameter(pipe, ARDB.BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM, systemType.Id);
      MEPUtils.TrySetLengthParameter(pipe, ARDB.BuiltInParameter.RBS_PIPE_DIAMETER_PARAM, diameter);
      pipe.Document.Regenerate();
      return true;
    }
    catch
    {
      // Reuse failed (e.g. the pipe is connected to fittings and cannot be moved) - recreate.
      return false;
    }
    finally
    {
      if (pipe.IsValidObject)
        pipe.Pinned = pinned;
    }
  }

  private ARDBP.Pipe Create(
    ARDB.Document doc,
    ARDBP.PipeType pipeType,
    ARDBP.PipingSystemType systemType,
    ARDB.Level level,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter)
  {
    ARDBP.Pipe pipe = ARDBP.Pipe.Create(doc, systemType.Id, pipeType.Id, level.Id, p0, p1);
    MEPUtils.TrySetLengthParameter(pipe, ARDB.BuiltInParameter.RBS_PIPE_DIAMETER_PARAM, diameter);
    return pipe;
  }

  private ARDBP.Pipe Reconstruct(
    ARDBP.Pipe pipe,
    ARDB.Document doc,
    ARDBP.PipeType pipeType,
    ARDBP.PipingSystemType systemType,
    ARDB.Level level,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter)
  {
    if (!this.Reuse(pipe, pipeType, systemType, p0, p1, diameter))
    {
      pipe = pipe.ReplaceElement(this.Create(doc, pipeType, systemType, level, p0, p1, diameter), AddPipe.ExcludeUniqueProperties);
      pipe?.Document.Regenerate();
    }
    return pipe;
  }
}
