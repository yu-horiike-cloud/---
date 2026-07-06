#region Namespaces
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
#endregion

namespace FsrpcDiagram.Test
{
    [Transaction(TransactionMode.Manual)]
    public class TestExportParamCmd : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)

        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Autodesk.Revit.ApplicationServices.Application app = uiapp.Application;
            Document doc = uidoc.Document;

            /*SharedParameterManager sharedParameterManager = new SharedParameterManager(doc);
            sharedParameterManager.SetPcColumnPlanParam();
            return Result.Succeeded;*/

            if (App.thisApp.FsrpcRelDiagram.GetIsParent(doc))
                return Result.Cancelled;

            RevisionDataViewModel revisionData = RevisionDataViewModel.CreateTestData();
            PcColumnPlanHistoryDataViewModel historyData = App.thisApp.FsrpcHistoryData.GetHistoryData(doc);
            if (historyData == null)
                historyData = PcColumnPlanHistoryDataViewModel.CreateTestData();
            PcColumnHistoryDlg dlg = new PcColumnHistoryDlg(uiapp, doc, revisionData, historyData);
            System.Windows.Interop.WindowInteropHelper x = new System.Windows.Interop.WindowInteropHelper(dlg)
            {
                Owner = Utilities.GetMainWindowHandle()
            };
            dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
            dlg.ShowDialog();


            //Utilities.ShowExceptionMessage("test");

            /*SaveFileDialog dialog = new SaveFileDialog()
            {
                Filter = "CSVファイル(*.csv) | *.csv",
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                //ExportMarkList(doc, dialog.FileName);
                //OutputTypeParameter(doc, dialog.FileName);

                //OutputInstanceParameter(uidoc, doc, dialog.FileName);

                //OutputGlobalParameter(doc, dialog.FileName);

                //ExportElementHeight(doc, dialog.FileName);

                OutputFamilyInstanceParameter(uidoc, doc, dialog.FileName);

                TaskDialog.Show("debug", "finish");
            }*/

            return Result.Succeeded;
        }

        /// <summary>
        /// ジオメトリのある要素の高さを出力
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="fileName"></param>
        void ExportElementHeight(Document doc, string fileName)
        {
            // 変換対象の柱
            List<FamilyInstance> columnTargetList = Utilities.GetConvertTargetColumnList(doc);

            // 変換対象の梁取得
            List<FamilyInstance> girderTargetList = Utilities.GetConvertTargetGirderList(doc);


            FileWriter writer = new FileWriter(fileName);

            writer.WriteCsv(new string[] { "ID", "名称", "カテゴリ", "ファミリ名", "タイプ名", "高さ", "Min", "Max" }, false);

            FilteredElementCollector collector = new FilteredElementCollector(doc).WhereElementIsNotElementType();

            // 変換対象柱・大梁以外の要素すべて取得
            List<Element> elements = (
                from Element elem in collector
                where columnTargetList.FindIndex(x => x.Id.IntegerValue == elem.Id.IntegerValue) < 0 &&
                girderTargetList.FindIndex(x => x.Id.IntegerValue == elem.Id.IntegerValue) < 0
                select elem).ToList().OrderBy(x => x.Id.IntegerValue).ToList();

            foreach (Element element in elements)
            {
                string[] vals;
                BoundingBoxXYZ box = element.get_BoundingBox(null);
                ElementType type = doc.GetElement(element.GetTypeId()) as ElementType;

                //if(element.Id.IntegerValue == 4910024)
                //{
                //	TaskDialog.Show("debug", "found");
                //}

                if (type != null)
                {
                    // ダイヤフラムなら出力しない
                    // キープランファミリなら出力しない
                    if (type.FamilyName == Const.DIAPHRAGM_FAMILYNAME ||
                        type.FamilyName == Const.KEYPLAN_COLUMN_FAMILYNAME ||
                        type.FamilyName == Const.KEYPLAN_MARKTAG_FAMILYNAME)
                        continue;
                }

                vals = new string[]
                {
                    element.Id.ToString(),
                    element.Name,
                    (element.Category != null ? element.Category.Name : string.Empty),
                    (type != null ? type.FamilyName : string.Empty),
                    (type != null ? type.Name : string.Empty),
                    (box != null ? Math.Round(UnitUtils.ConvertFromInternalUnits(box.Max.Z, UnitTypeId.Millimeters), 3).ToString() : string.Empty),
					//(box != null ? box.Min.ToString() : string.Empty),
					//(box != null ? box.Max.ToString() : string.Empty)
					(box != null ? Math.Round(UnitUtils.ConvertFromInternalUnits(box.Min.Z, UnitTypeId.Millimeters), 3).ToString() : string.Empty),
                    (box != null ? Math.Round(UnitUtils.ConvertFromInternalUnits(box.Max.Z, UnitTypeId.Millimeters), 3).ToString() : string.Empty)
                };


                writer.WriteCsv(vals);
            }

            // 大梁出力
            writer.WriteCsv(new string[] { "ID", "名称", "カテゴリ", "ファミリ名", "タイプ名", "始端", "終端" });


            foreach (FamilyInstance girder in girderTargetList)
            {
                ElementType type = doc.GetElement(girder.GetTypeId()) as ElementType;
                string[] vals = new string[]
                {
                    girder.Id.ToString(),
                    girder.Name,
                    (girder.Category != null ? girder.Category.Name : string.Empty),
                    (type != null ? type.FamilyName : string.Empty),
                    (type != null ? type.Name : string.Empty),
                    UnitUtils.ConvertFromInternalUnits(girder.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION).AsDouble(), UnitTypeId.Millimeters).ToString(),
                    UnitUtils.ConvertFromInternalUnits(girder.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION).AsDouble(), UnitTypeId.Millimeters).ToString(),
                };


                writer.WriteCsv(vals);
            }



            writer.Dispose();
        }


        void ExportMarkList(Document doc, string fileName)
        {
            List<string> markList = Utilities.GetConvertTargetColumnMarkList(doc);

            FileWriter writer = new FileWriter(fileName);

            writer.WriteCsv(new string[] { "Mark" }, false);

            foreach (string mark in markList)
            {
                string[] vals = new string[]
                {
                    mark
                };

                writer.WriteCsv(vals);
            }
            writer.Dispose();

        }

        /// <summary>
        /// グローバルパラメータ出力
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="fileName"></param>
        public void OutputGlobalParameter(Document doc, string fileName)
        {
            if (!GlobalParametersManager.AreGlobalParametersAllowed(doc))
                return;

            List<ElementId> ids = GlobalParametersManager.GetGlobalParametersOrdered(doc).ToList();

            FileWriter writer = new FileWriter(fileName);

            writer.WriteCsv(new string[] { "Name", "Value" }, false);

            foreach (ElementId id in ids)
            {
                GlobalParameter param = doc.GetElement(id) as GlobalParameter;
                if (param == null)
                    continue;

                ParameterValue paramValue = param.GetValue();


                string strValue = string.Empty;
                Type paramValueType = paramValue.GetType();
                if (paramValueType == typeof(IntegerParameterValue))
                {
                    strValue = (paramValue as IntegerParameterValue).Value.ToString();
                }
                else if (paramValueType == typeof(DoubleParameterValue))
                {
                    if (param.GetDefinition().ParameterType == ParameterType.Length)
                        strValue = UnitUtils.ConvertFromInternalUnits((paramValue as DoubleParameterValue).Value, UnitTypeId.Millimeters).ToString();
                    else
                        strValue = (paramValue as DoubleParameterValue).Value.ToString();
                }
                else if (paramValueType == typeof(StringParameterValue))
                {
                    strValue = (paramValue as StringParameterValue).Value;
                }

                string[] vals = new string[]
                {
                    param.Name,
                    strValue,
                };

                writer.WriteCsv(vals);

            }
            writer.Dispose();
        }

        /// <summary>
        /// インスタンスパラメータ出力
        /// </summary>
        /// <param name="uidoc"></param>
        /// <param name="doc"></param>
        /// <param name="fileName"></param>
        public void OutputInstanceParameter(UIDocument uidoc, Document doc, string fileName)
        {
            // 選択オブジェクト取得
            List<ElementId> selectIds = uidoc.Selection.GetElementIds().ToList();
            if (selectIds.Count != 1)
                return;

            bool isFamily = doc.IsFamilyDocument;

            FamilyInstance familyInstance = doc.GetElement(selectIds[0]) as FamilyInstance;
            if (familyInstance == null)
                return;

            FileWriter writer = new FileWriter(fileName);

            writer.WriteCsv(new string[] { "Group", "Name", "Value", "GlobalParam" }, false);


            foreach (Parameter param in familyInstance.GetOrderedParameters())
            {
                string strValue = string.Empty;

                switch (param.StorageType)
                {
                    case StorageType.Double:
                        strValue = UnitUtils.ConvertFromInternalUnits(param.AsDouble(), UnitTypeId.Millimeters).ToString();
                        break;
                    case StorageType.ElementId:
                        strValue = param.AsElementId().ToString();
                        break;
                    case StorageType.Integer:
                        strValue = param.AsInteger().ToString();
                        break;
                    case StorageType.String:
                        strValue = param.AsString();
                        break;
                }
                if (!isFamily)
                {
                    GlobalParameter gParam = doc.GetElement(param.GetAssociatedGlobalParameter()) as GlobalParameter;
                    string[] vals = new string[]
                    {
                        param.Definition.ParameterGroup.ToString(),
                        param.Definition.Name,
                        strValue,
                        gParam != null ? gParam.Name : string.Empty,
                    };

                    writer.WriteCsv(vals);
                }
                else
                {
                    FamilyParameter fParam = doc.FamilyManager.GetAssociatedFamilyParameter(param);

                    string[] vals = new string[]
                    {
                        param.Definition.ParameterGroup.ToString(),
                        param.Definition.Name,
                        strValue,
                        fParam != null ? fParam.Definition.Name : string.Empty,

                    };

                    writer.WriteCsv(vals);
                }


            }
            writer.Dispose();
        }

        public void OutputFamilyInstanceParameter(UIDocument uidoc, Document familyDoc, string fileName)
        {
            if (!familyDoc.IsFamilyDocument)
                return;

            List<string> paramNameList = new List<string>();
            Dictionary<string, List<TestParamModel>> data = new Dictionary<string, List<TestParamModel>>();

            // タイプ属性名称を全て取得
            FamilyManager manager = familyDoc.FamilyManager;
            IList<FamilyParameter> parameters = manager.GetParameters();

            foreach (FamilyType familyType in manager.Types)
            {
                List<TestParamModel> paramModels = new List<TestParamModel>();

                foreach (FamilyParameter parameter in parameters)
                {
                    if (parameter.IsInstance) continue;

                    if (paramNameList.FindIndex(x => x == parameter.Definition.Name) < 0)
                        paramNameList.Add(parameter.Definition.Name);

                    string strValue = string.Empty;

                    switch (parameter.StorageType)
                    {
                        case StorageType.Double:
                            double? dVal = familyType.AsDouble(parameter);
                            if (dVal == null)
                                strValue = "null";
                            else
                                strValue = UnitUtils.ConvertFromInternalUnits((double)dVal, UnitTypeId.Millimeters).ToString();
                            break;
                        case StorageType.ElementId:
                            strValue = familyType.AsElementId(parameter).ToString();
                            break;
                        case StorageType.Integer:
                            strValue = familyType.AsInteger(parameter).ToString();
                            break;
                        case StorageType.String:
                            strValue = familyType.AsString(parameter);
                            break;

                    }

                    paramModels.Add(new TestParamModel() { ParamName = parameter.Definition.Name, ParamVal = strValue, Formula = parameter.Formula });
                }

                data.Add(familyType.Name, paramModels);
            }

            FileWriter writer = new FileWriter(fileName);

            // ヘッダ
            string[] header = new string[]
            {
                "タイプ",
                "Name",
                "Value",
                "Formula",
            };

            writer.WriteCsv(header, false);

            foreach (string paramName in paramNameList)
            {
                foreach (KeyValuePair<string, List<TestParamModel>> item in data)
                {
                    List<string> vals = new List<string>();
                    vals.Add(item.Key);

                    int index = item.Value.FindIndex(x => x.ParamName == paramName);
                    if (index >= 0)
                    {
                        vals.Add(item.Value[index].ParamName);
                        vals.Add(item.Value[index].ParamVal);
                        vals.Add(item.Value[index].Formula);

                    }
                    else
                    {
                        vals.Add("NULL");
                        vals.Add("NULL");
                        vals.Add("NULL");
                    }

                    writer.WriteCsv(vals.ToArray());
                }

            }
            writer.Dispose();
        }

        public void OutputTypeParameter(Document doc, string fileName)
        {

            if (!doc.IsFamilyDocument)
                return;

            List<string> paramNameList = new List<string>();
            Dictionary<string, List<TestParamModel>> data = new Dictionary<string, List<TestParamModel>>();

            // タイプ属性名称を全て取得
            FamilyManager manager = doc.FamilyManager;
            IList<FamilyParameter> parameters = manager.GetParameters();

            foreach (FamilyType familyType in manager.Types)
            {
                List<TestParamModel> paramModels = new List<TestParamModel>();

                foreach (FamilyParameter parameter in parameters)
                {
                    if (parameter.IsInstance) continue;

                    if (paramNameList.FindIndex(x => x == parameter.Definition.Name) < 0)
                        paramNameList.Add(parameter.Definition.Name);

                    string strValue = string.Empty;

                    switch (parameter.StorageType)
                    {
                        case StorageType.Double:
                            double? dVal = familyType.AsDouble(parameter);
                            if (dVal == null)
                                strValue = "null";
                            else
                                strValue = UnitUtils.ConvertFromInternalUnits((double)dVal, UnitTypeId.Millimeters).ToString();
                            break;
                        case StorageType.ElementId:
                            strValue = familyType.AsElementId(parameter).ToString();
                            break;
                        case StorageType.Integer:
                            strValue = familyType.AsInteger(parameter).ToString();
                            break;
                        case StorageType.String:
                            strValue = familyType.AsString(parameter);
                            break;

                    }

                    paramModels.Add(new TestParamModel() { ParamName = parameter.Definition.Name, ParamVal = strValue });
                }

                data.Add(familyType.Name, paramModels);
            }

            FileWriter writer = new FileWriter(fileName);

            // ヘッダ
            List<string> header = new List<string>();
            header.Add("タイプ名称");
            header.AddRange(paramNameList);
            writer.WriteCsv(header.ToArray(), false);

            foreach (KeyValuePair<string, List<TestParamModel>> item in data)
            {
                List<string> vals = new List<string>();
                vals.Add(item.Key);
                foreach (string paramName in paramNameList)
                {
                    int index = item.Value.FindIndex(x => x.ParamName == paramName);
                    if (index >= 0)
                        vals.Add(item.Value[index].ParamVal);
                    else
                        vals.Add("NULL");
                }

                writer.WriteCsv(vals.ToArray());

            }

            writer.Dispose();
        }

    }
}
