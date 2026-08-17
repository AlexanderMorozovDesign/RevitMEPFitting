
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

#nullable enable
namespace Grasshopper.Kernel;

internal static class GH_ComponentParamServerExtension
{
  private static bool Requires<T>(
    #nullable disable
    IGH_Component component,
    IGH_DataAccess access,
    int index,
    T value,
    Predicate<T> predicate)
  {
    // NOTE: the original (RevitRebar) version also probed for IGH_RuntimeContract, but that
    // interface is internal in current Grasshopper 8 NuGet packages; none of our components
    // implement it, so the plain runtime-message path is equivalent here.
    if (predicate(value))
      return true;
    ((IGH_ActiveObject) component).AddRuntimeMessage((GH_RuntimeMessageLevel) 20, $"Input parameter '{((IGH_InstanceDescription) component.Params.Input[index]).NickName}' collected invalid data.");
    return false;
  }

  internal static int IndexOf(this IList<IGH_Param> list, string name, out IGH_Param value)
  {
    value = (IGH_Param) null;
    for (int index = 0; index < list.Count; ++index)
    {
      IGH_Param ighParam = list[index];
      if (((IGH_InstanceDescription) ighParam).Name == name)
      {
        value = ighParam;
        return index;
      }
    }
    return -1;
  }

  public static T Input<T>(this GH_ComponentParamServer parameters, string name) where T : class, IGH_Param
  {
    IGH_Param ighParam;
    return parameters.Input.IndexOf(name, out ighParam) >= 0 ? ighParam as T : default (T);
  }

  public static T Output<T>(this GH_ComponentParamServer parameters, string name) where T : class, IGH_Param
  {
    IGH_Param ighParam;
    return parameters.Output.IndexOf(name, out ighParam) >= 0 ? ighParam as T : default (T);
  }

  public static bool TryGetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T? value)
    where T : struct
  {
    return parameters.TryGetData<T>(DA, name, out value, (Predicate<T>) (x => true));
  }

  public static bool TryGetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T value)
    where T : class
  {
    return parameters.TryGetData<T>(DA, name, out value, (Predicate<T>) (x => true));
  }

  public static bool GetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T value)
    where T : class
  {
    return parameters.GetData<T>(DA, name, out value, (Predicate<T>) (x => true));
  }

  public static bool GetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T? value)
    where T : struct
  {
    return parameters.GetData<T>(DA, name, out value, (Predicate<T>) (x => true));
  }

  public static bool TryGetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T? value,
    Predicate<T> predicate)
    where T : struct
  {
    value = new T?();
    IGH_Param ighParam;
    int index = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam == null || (int) ighParam.DataType <= 1)
      return true;
    if (DA.GetData<T?>(index, ref value))
      return GH_ComponentParamServerExtension.Requires<T>(parameters.Owner, DA, index, value.Value, predicate);
    value = new T?();
    return false;
  }

  public static bool TryGetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T value,
    Predicate<T> predicate)
    where T : class
  {
    value = default (T);
    IGH_Param ighParam;
    int index = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam == null || (int) ighParam.DataType <= 1)
      return true;
    if (DA.GetData<T>(index, ref value))
      return GH_ComponentParamServerExtension.Requires<T>(parameters.Owner, DA, index, value, predicate);
    value = default (T);
    return false;
  }

  public static bool GetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T? value,
    Predicate<T> predicate)
    where T : struct
  {
    value = new T?();
    IGH_Param ighParam;
    int index = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam == null || (int) ighParam.DataType <= 1)
      return false;
    if (DA.GetData<T?>(index, ref value))
      return GH_ComponentParamServerExtension.Requires<T>(parameters.Owner, DA, index, value.Value, predicate);
    value = new T?();
    return false;
  }

  public static bool GetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out T value,
    Predicate<T> predicate)
    where T : class
  {
    value = default (T);
    IGH_Param ighParam;
    int index = parameters.Input.IndexOf(name, out ighParam);
    return ighParam != null && (int) ighParam.DataType > 1 && DA.GetData<T>(index, ref value) && GH_ComponentParamServerExtension.Requires<T>(parameters.Owner, DA, index, value, predicate);
  }

  public static bool TryGetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out IList<T?> values)
    where T : struct
  {
    IGH_Param ighParam;
    int num = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam != null && (int) ighParam.DataType > 1 && !ighParam.VolatileData.IsEmpty)
    {
      List<IGH_Goo> ighGooList = new List<IGH_Goo>();
      if (DA.GetDataList<IGH_Goo>(num, ighGooList))
      {
        values = (IList<T?>) new T?[ighGooList.Count];
        int index = 0;
        foreach (IGH_Goo ighGoo in ighGooList)
        {
          if (ighGoo != null)
          {
            if (ighGoo is T obj)
              values[index] = new T?(obj);
            else if (ighGoo.CastTo<T>(out obj))
              values[index] = new T?(obj);
          }
          ++index;
        }
        return true;
      }
    }
    values = (IList<T?>) null;
    return true;
  }

  public static bool TryGetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out IList<T> values)
  {
    IGH_Param ighParam;
    int num = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam != null && (int) ighParam.DataType > 1 && !ighParam.VolatileData.IsEmpty)
    {
      List<IGH_Goo> ighGooList = new List<IGH_Goo>();
      if (DA.GetDataList<IGH_Goo>(num, ighGooList))
      {
        values = (IList<T>) new T[ighGooList.Count];
        bool flag = typeof (IGH_Goo).IsAssignableFrom(typeof (T));
        int index = 0;
        foreach (IGH_Goo ighGoo in ighGooList)
        {
          if (ighGoo != null)
          {
            if (ighGoo is T obj)
              values[index] = obj;
            else if (ighGoo.CastTo<T>(out obj))
              values[index] = obj;
            else if (flag)
            {
              IGH_Goo instance = (IGH_Goo) Activator.CreateInstance(typeof (T));
              if (instance.CastFrom((object) ighGoo))
                values[index] = (T) instance;
            }
          }
          ++index;
        }
        return true;
      }
    }
    values = (IList<T>) null;
    return true;
  }

  public static bool GetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out IList<T?> values)
    where T : struct
  {
    IGH_Param ighParam;
    int num = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam != null && (int) ighParam.DataType > 1)
    {
      List<IGH_Goo> ighGooList = new List<IGH_Goo>();
      if (DA.GetDataList<IGH_Goo>(num, ighGooList))
      {
        values = (IList<T?>) new T?[ighGooList.Count];
        bool flag = typeof (IGH_Goo).IsAssignableFrom(typeof (T));
        int index = 0;
        foreach (IGH_Goo ighGoo in ighGooList)
        {
          if (ighGoo != null)
          {
            if (ighGoo is T direct)
            {
              values[index] = new T?(direct);
            }
            else
            {
              T obj;
              if (ighGoo.CastTo<T>(out obj))
                values[index] = new T?(obj);
              else if (flag)
              {
                IGH_Goo instance = (IGH_Goo) Activator.CreateInstance(typeof (T));
                if (instance.CastFrom((object) ighGoo))
                  values[index] = new T?((T) instance);
              }
            }
          }
          ++index;
        }
        return true;
      }
    }
    values = (IList<T?>) null;
    return false;
  }

  public static bool GetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    out IList<T> values)
  {
    IGH_Param ighParam;
    int num = parameters.Input.IndexOf(name, out ighParam);
    if (ighParam != null && (int) ighParam.DataType > 1)
    {
      List<IGH_Goo> ighGooList = new List<IGH_Goo>();
      if (DA.GetDataList<IGH_Goo>(num, ighGooList))
      {
        values = (IList<T>) new T[ighGooList.Count];
        bool flag = typeof (IGH_Goo).IsAssignableFrom(typeof (T));
        int index = 0;
        foreach (IGH_Goo ighGoo in ighGooList)
        {
          if (ighGoo != null)
          {
            if (ighGoo is T obj)
              values[index] = obj;
            else if (ighGoo.CastTo<T>(out obj))
              values[index] = obj;
            else if (flag)
            {
              IGH_Goo instance = (IGH_Goo) Activator.CreateInstance(typeof (T));
              if (instance.CastFrom((object) ighGoo))
                values[index] = (T) instance;
            }
          }
          ++index;
        }
        return true;
      }
    }
    values = (IList<T>) null;
    return false;
  }

  public static bool TrySetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<T?> value)
    where T : struct
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    if (num < 0)
      return false;
    T? nullable = value();
    return nullable.HasValue ? DA.SetData(num, (object) nullable.Value) : DA.SetData(num, (object) null);
  }

  public static bool TrySetData<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<T> value)
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    return num >= 0 && DA.SetData(num, (object) value());
  }

  public static bool TrySetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<IEnumerable<T?>> list)
    where T : struct
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    return num >= 0 && DA.SetDataList(num, (IEnumerable) list().Select<T?, object>((Func<T?, object>) (x => !x.HasValue ? (object) null : (object) x.Value)));
  }

  public static bool TrySetDataList<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<IEnumerable<T>> list)
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    return num >= 0 && DA.SetDataList(num, (IEnumerable) list());
  }

  public static bool TrySetDataTree<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<IEnumerable<IEnumerable<T?>>> tree)
    where T : struct
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    return num >= 0 && DA.SetDataTree(num, (IGH_DataTree) (ValueType) new GH_ComponentParamServerExtension.DataTree<T?>(DA.ParameterTargetPath(num).AppendElement(DA.ParameterTargetIndex(num)), tree()));
  }

  public static bool TrySetDataTree<T>(
    this GH_ComponentParamServer parameters,
    IGH_DataAccess DA,
    string name,
    Func<IEnumerable<IEnumerable<T>>> tree)
  {
    int num = parameters.Output.IndexOf(name, out IGH_Param _);
    return num >= 0 && DA.SetDataTree(num, (IGH_DataTree) (ValueType) new GH_ComponentParamServerExtension.DataTree<T>(DA.ParameterTargetPath(num).AppendElement(DA.ParameterTargetIndex(num)), tree()));
  }

  internal static IEnumerable<TSource> TakeWhileIsNotEscapeKeyDown<TSource>(
    this IEnumerable<TSource> source,
    IGH_DocumentObject documentObject)
  {
    if (source == null)
      throw new ArgumentNullException(nameof (source));
    GH_Document document = documentObject != null ? documentObject.OnPingDocument() : throw new ArgumentNullException(nameof (documentObject));
    foreach (TSource source1 in source)
    {
      if (GH_Document.IsEscapeKeyDown())
      {
        GH_Document ghDocument = document;
        if (ghDocument != null)
        {
          ghDocument.RequestAbortSolution();
          break;
        }
        break;
      }
      yield return source1;
    }
  }

  private readonly struct DataTree<T>(GH_Path path, IEnumerable<IEnumerable<T>> enumerable) : 
    IGH_DataTree
  {
    private readonly GH_Path Path = path;
    private readonly IEnumerable<IEnumerable<T>> Enumerable = enumerable;

    bool IGH_DataTree.MergeWithParameter(IGH_Param param)
    {
      if (param == null)
        return false;
      if (this.Enumerable == null)
        return param.AddVolatileDataList(this.Path.AppendElement(0), (IEnumerable) null);
      int num = 0;
      foreach (IEnumerable<T> objs in this.Enumerable)
        param.AddVolatileDataList(this.Path.AppendElement(num++), (IEnumerable) objs);
      return true;
    }
  }
}
