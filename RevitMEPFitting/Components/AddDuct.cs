// Add Duct component.
//
// Creates (and tracks) an Autodesk.Revit.DB.Mechanical.Duct from a straight Rhino curve.
// Same ElementTrackerComponent pattern as AddPipe.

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
using ARDBM = Autodesk.Revit.DB.Mechanical;

#nullable disable
namespace RevitMEPFitting;

public class AddDuct : ElementTrackerComponent
{
  private const string _duct_ = "Duct";

  private static readonly ARDB.BuiltInParameter[] ExcludeUniqueProperties = new ARDB.BuiltInParameter[]
  {
    ARDB.BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM,
    ARDB.BuiltInParameter.ELEM_FAMILY_PARAM,
    ARDB.BuiltInParameter.ELEM_TYPE_PARAM,
    ARDB.BuiltInParameter.ALL_MODEL_MARK,
  };

  public override Guid ComponentGuid => new Guid("C7F82E41-6A5D-4B93-8E17-2D9B4C60A8F3");

  public override GH_Exposure Exposure => GH_Exposure.primary;

  protected override string IconTag => "D";

  public AddDuct()
    : base("Add Duct", "Duct", "Given a line-like curve, creates a Duct in the active Revit document", "RevitMEP", "Elements")
  {
  }

  protected override ParamDefinition[] Inputs => AddDuct.inputs;

  protected override ParamDefinition[] Outputs => AddDuct.outputs;

  private static readonly ParamDefinition[] inputs;

  private static readonly ParamDefinition[] outputs;

  static AddDuct()
  {
    try
    {
      DebugLog.Write("AddDuct .cctor: start");
      inputs = new ParamDefinition[]
      {
        new ParamDefinition(new Param_Curve
        {
          Name = "Curve",
          NickName = "C",
          Description = "Duct axis (straight line; for a curved axis the end points are used)",
          Access = GH_ParamAccess.item,
        }),
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.ElementType
        {
          Name = "Type",
          NickName = "T",
          Description = "Duct Type. Defaults to the first Duct Type in the document",
          Access = GH_ParamAccess.item,
          Optional = true,
          SelectedBuiltInCategory = ARDB.BuiltInCategory.OST_DuctCurves,
        }),
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.ElementType
        {
          Name = "System Type",
          NickName = "S",
          Description = "Duct System Type. Defaults to the first Duct System Type in the document",
          Access = GH_ParamAccess.item,
          Optional = true,
          SelectedBuiltInCategory = ARDB.BuiltInCategory.OST_DuctSystem,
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
          Description = "Round duct diameter in millimeters. Defaults to the type default",
          Access = GH_ParamAccess.item,
          Optional = true,
        }),
        new ParamDefinition(new Param_Number
        {
          Name = "Width",
          NickName = "W",
          Description = "Rectangular duct width in millimeters. Defaults to the type default",
          Access = GH_ParamAccess.item,
          Optional = true,
        }),
        new ParamDefinition(new Param_Number
        {
          Name = "Height",
          NickName = "H",
          Description = "Rectangular duct height in millimeters. Defaults to the type default",
          Access = GH_ParamAccess.item,
          Optional = true,
        }),
      };
      outputs = new ParamDefinition[]
      {
        new ParamDefinition(new RhinoInside.Revit.GH.Parameters.Element
        {
          Name = "Duct",
          NickName = "D",
          Description = "Created Duct element",
        }),
      };
      DebugLog.Write("AddDuct .cctor: done");
    }
    catch (Exception ex)
    {
      DebugLog.Write("AddDuct .cctor: EXCEPTION " + ex);
      throw;
    }
  }

  protected override void TrySolveInstance(IGH_DataAccess DA)
  {
    RhinoInside.Revit.GH.Types.Document doc;
    if (!RhinoInside.Revit.GH.Parameters.Document.TryGetDocumentOrCurrent(this, DA, "Document", out doc) || !doc.IsValid)
      return;

    this.ReconstructElement<ARDBM.Duct>(doc.Value, _duct_, duct =>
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
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Curve is not a straight line; the duct is created between its end points.");

      ARDB.XYZ p0 = curve.PointAtStart.ToXYZ();
      ARDB.XYZ p1 = curve.PointAtEnd.ToXYZ();
      if (p0.DistanceTo(p1) < doc.Value.Application.ShortCurveTolerance)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve is too short to create a duct.");
        return null;
      }

      ARDBM.DuctType ductType;
      if (!this.Params.TryGetData(DA, "Type", out ductType, x => x.IsValidObject))
        return null;
      if (ductType == null)
        ductType = MEPUtils.GetFirstElementOfClass<ARDBM.DuctType>(doc.Value);
      if (ductType == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No Duct Type found in the document.");
        return null;
      }

      ARDBM.MechanicalSystemType systemType;
      if (!this.Params.TryGetData(DA, "System Type", out systemType, x => x.IsValidObject))
        return null;
      if (systemType == null)
        systemType = MEPUtils.GetFirstElementOfClass<ARDBM.MechanicalSystemType>(doc.Value);
      if (systemType == null)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No Duct System Type found in the document.");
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
      double? width;
      this.Params.TryGetData(DA, "Width", out width);
      double? height;
      this.Params.TryGetData(DA, "Height", out height);

      try
      {
        duct = this.Reconstruct(duct, doc.Value, ductType, systemType, level, p0, p1, diameter, width, height);
      }
      catch (Exception ex)
      {
        this.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"Duct creation failed: {ex.Message}");
        return null;
      }

      DA.SetData(_duct_, duct);
      return duct;
    });
  }

  private static void ApplySize(ARDBM.Duct duct, double? diameter, double? width, double? height)
  {
    MEPUtils.TrySetLengthParameter(duct, ARDB.BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, diameter);
    MEPUtils.TrySetLengthParameter(duct, ARDB.BuiltInParameter.RBS_CURVE_WIDTH_PARAM, width);
    MEPUtils.TrySetLengthParameter(duct, ARDB.BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, height);
  }

  private bool Reuse(
    ARDBM.Duct duct,
    ARDBM.DuctType ductType,
    ARDBM.MechanicalSystemType systemType,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter,
    double? width,
    double? height)
  {
    if (duct == null || !duct.IsValidObject)
      return false;

    bool pinned = duct.Pinned;
    try
    {
      duct.Pinned = false;
      if (ductType.Id != duct.GetTypeId())
        duct.ChangeTypeId(ductType.Id);

      if (!(duct.Location is ARDB.LocationCurve location))
        return false;
      location.Curve = ARDB.Line.CreateBound(p0, p1);

      MEPUtils.TrySetElementIdParameter(duct, ARDB.BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM, systemType.Id);
      AddDuct.ApplySize(duct, diameter, width, height);
      duct.Document.Regenerate();
      return true;
    }
    catch
    {
      // Reuse failed (e.g. the duct is connected to fittings and cannot be moved) - recreate.
      return false;
    }
    finally
    {
      if (duct.IsValidObject)
        duct.Pinned = pinned;
    }
  }

  private ARDBM.Duct Create(
    ARDB.Document doc,
    ARDBM.DuctType ductType,
    ARDBM.MechanicalSystemType systemType,
    ARDB.Level level,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter,
    double? width,
    double? height)
  {
    ARDBM.Duct duct = ARDBM.Duct.Create(doc, systemType.Id, ductType.Id, level.Id, p0, p1);
    AddDuct.ApplySize(duct, diameter, width, height);
    return duct;
  }

  private ARDBM.Duct Reconstruct(
    ARDBM.Duct duct,
    ARDB.Document doc,
    ARDBM.DuctType ductType,
    ARDBM.MechanicalSystemType systemType,
    ARDB.Level level,
    ARDB.XYZ p0,
    ARDB.XYZ p1,
    double? diameter,
    double? width,
    double? height)
  {
    if (!this.Reuse(duct, ductType, systemType, p0, p1, diameter, width, height))
    {
      duct = duct.ReplaceElement(this.Create(doc, ductType, systemType, level, p0, p1, diameter, width, height), AddDuct.ExcludeUniqueProperties);
      duct?.Document.Regenerate();
    }
    return duct;
  }
}
