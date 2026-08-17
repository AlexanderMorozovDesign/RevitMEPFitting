using System;
using System.Collections.Generic;
using System.Linq;

using ARDB = Autodesk.Revit.DB;

#nullable disable
namespace RevitMEPFitting.Utils;

internal static class MEPUtils
{
  // Free (unconnected) physical end connectors of an MEP curve (pipe/duct/cable tray/conduit).
  public static IEnumerable<ARDB.Connector> FreeEndConnectors(ARDB.MEPCurve curve)
  {
    if (curve?.ConnectorManager == null)
      yield break;

    foreach (ARDB.Connector connector in curve.ConnectorManager.Connectors)
    {
      if (connector.ConnectorType == ARDB.ConnectorType.End && !connector.IsConnected)
        yield return connector;
    }
  }

  // Pair of free connectors (one per element) with the smallest distance between origins.
  public static bool TryGetClosestFreeConnectors(
    ARDB.MEPCurve a,
    ARDB.MEPCurve b,
    out ARDB.Connector connectorA,
    out ARDB.Connector connectorB)
  {
    connectorA = null;
    connectorB = null;
    double best = double.MaxValue;

    foreach (ARDB.Connector ca in FreeEndConnectors(a))
    {
      foreach (ARDB.Connector cb in FreeEndConnectors(b))
      {
        double distance = ca.Origin.DistanceTo(cb.Origin);
        if (distance < best)
        {
          best = distance;
          connectorA = ca;
          connectorB = cb;
        }
      }
    }

    return connectorA != null && connectorB != null;
  }

  // Free connector of 'curve' closest to the given point (used for tee/cross branches).
  public static ARDB.Connector GetClosestFreeConnector(ARDB.MEPCurve curve, ARDB.XYZ point)
  {
    ARDB.Connector result = null;
    double best = double.MaxValue;

    foreach (ARDB.Connector connector in FreeEndConnectors(curve))
    {
      double distance = connector.Origin.DistanceTo(point);
      if (distance < best)
      {
        best = distance;
        result = connector;
      }
    }

    return result;
  }

  public static ARDB.Level GetNearestLevel(ARDB.Document doc, double elevation)
  {
    ARDB.Level nearest = null;
    double best = double.MaxValue;

    foreach (ARDB.Level level in new ARDB.FilteredElementCollector(doc)
      .OfClass(typeof(ARDB.Level))
      .Cast<ARDB.Level>())
    {
      double distance = Math.Abs(level.ProjectElevation - elevation);
      if (distance < best)
      {
        best = distance;
        nearest = level;
      }
    }

    return nearest;
  }

  public static T GetFirstElementOfClass<T>(ARDB.Document doc) where T : ARDB.Element
  {
    return new ARDB.FilteredElementCollector(doc)
      .OfClass(typeof(T))
      .Cast<T>()
      .FirstOrDefault();
  }

  // Length parameters (diameter/width/height) are exposed to the user in millimeters,
  // Revit stores them internally in feet.
  public static bool TrySetLengthParameter(ARDB.Element element, ARDB.BuiltInParameter parameter, double? millimeters)
  {
    if (!millimeters.HasValue || element == null)
      return false;

    ARDB.Parameter param = element.get_Parameter(parameter);
    if (param == null || param.IsReadOnly)
      return false;

    return param.Set(ARDB.UnitUtils.ConvertToInternalUnits(millimeters.Value, ARDB.UnitTypeId.Millimeters));
  }

  public static bool TrySetElementIdParameter(ARDB.Element element, ARDB.BuiltInParameter parameter, ARDB.ElementId id)
  {
    if (element == null || id == null)
      return false;

    ARDB.Parameter param = element.get_Parameter(parameter);
    if (param == null || param.IsReadOnly)
      return false;

    if (param.AsElementId() == id)
      return true;

    return param.Set(id);
  }
}
