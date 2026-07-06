using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace FsrpcDiagram.Test
{

    [Transaction(TransactionMode.Manual)]
    public class TestMainRebarGroupCmd : IExternalCommand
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

            SaveFileDialog dialog = new SaveFileDialog()
            {
                Filter = "CSVファイル(*.csv) | *.csv",
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                Dictionary<string, List<MainRebarGroupModel>> map = Utilities.GroupMainRebar(doc);

                CreateSchedule(doc, map);

                FileWriter writer = new FileWriter(dialog.FileName);
                int groupNo = 1;

                foreach (KeyValuePair<string, List<MainRebarGroupModel>> item in map)
                {
                    foreach (MainRebarGroupModel group in item.Value)
                    {
                        List<string> vals = new List<string>();
                        vals.Add(string.Format("グループ番号：{0:D3}", groupNo));
                        vals.Add("符号：" + item.Key);
                        
                        foreach (MainRebarGridLocationModel member in group.GridLocationList)
                        {
                            vals.Add("マーク：" + member.GridLocation);
                            vals.Add("柱一覧：" + GetColumnLstId(member.ColumnList));
                            vals.Add("柱高さ：" + GetColumnHeight(member.ColumnList));
                            // 拡張ストレージ
                            vals.Add(GetBaseInfoList(doc, member.ColumnList));
                            vals.Add(GetGirderInfoList(doc, member.ColumnList));
                        }
                        groupNo++;
                        writer.WriteCsv(vals.ToArray(), false, true);
                    }
                }
                writer.Dispose();

                TaskDialog.Show("debug", "finish");
            }

            return Result.Succeeded;
        }

        bool CreateSchedule(Document doc, Dictionary<string, List<MainRebarGroupModel>> map)
        {
            using (TransactionGroup tg = new TransactionGroup(doc, "主筋計画図集計表作成test"))
            {
                tg.Start();
                try
                {
                    // グループ番号設定
                    if (!SetParameter(doc, map, out List<string> groupList))
                    {
                        tg.RollBack();
                        return false;
                    }


                    // グループ分集計表を作成
                    /*
                    if (!CreateSchedule(doc, groupList, out List<ViewSchedule> scheduleList))
                    {
                        tg.RollBack();
                        return false;
                    }*/

                    tg.Assimilate();

                }
                catch (Exception e)
                {
                    tg.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }

            return true;
        }

        bool SetParameter(Document doc, Dictionary<string, List<MainRebarGroupModel>> map, out List<string> groupList)
        {
            groupList = new List<string>();
            int groupNo = 1;
            using (Transaction t = new Transaction(doc, "test"))
            {
                try
                {
                    t.Start();

                    foreach (KeyValuePair<string, List<MainRebarGroupModel>> markGroup in map)
                    {
                        foreach (MainRebarGroupModel group in markGroup.Value)
                        {
                            foreach (MainRebarGridLocationModel member in group.GridLocationList)
                            {
                                member.ColumnList.ForEach(x => x.Column.LookupParameter(Const.REBAR_PARAM_MAINREBARGROUP).Set(string.Format("{0:D3}", groupNo)));
                                member.ColumnList.First().Column.LookupParameter(Const.REBAR_PARAM_LAYERTYPE).Set((int)Const.LAYER_TYPE.BOTTOM);

                                for (int i = 1; i < member.ColumnList.Count - 1; i++)
                                {
                                    member.ColumnList[i].Column.LookupParameter(Const.REBAR_PARAM_LAYERTYPE).Set((int)Const.LAYER_TYPE.MIDDLE);
                                }
                                if (member.ColumnList.Count >= 2)
                                    member.ColumnList.Last().Column.LookupParameter(Const.REBAR_PARAM_LAYERTYPE).Set((int)Const.LAYER_TYPE.TOP);

                            }
                            groupList.Add(string.Format("{0:D3}", groupNo));
                            groupNo++;
                        }
                    }


                    t.Commit();
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }


            return true;
        }

        string GetBaseInfoList(Document doc, List<MainRebarColumnModel> columnList)
        {
            FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;
            return string.Join("-", columnList.Select(p => fsrpcColumnData.GetBaseInfo(doc, p.Column)));
        }

        string GetGirderInfoList(Document doc, List<MainRebarColumnModel> cols)
        {
            FsrpcColumnData fsrpcColumnData = App.thisApp.FsrpcColumnData;
            return string.Join("-", cols.Select(p => fsrpcColumnData.GetGirderInfo(doc, p.Column)));
        }

        string GetColumnLstId(List<MainRebarColumnModel> columnList)
        {
            return string.Join("-", columnList.Select(p => p.Column.Id.IntegerValue.ToString()));
        }

        string GetColumnHeight(List<MainRebarColumnModel> cols)
        {
            return string.Join("-", cols.Select(p => UnitUtils.ConvertFromInternalUnits(ColumnUtilities.GetHeight(p.Column), UnitTypeId.Millimeters).ToString("N0")));
        }

        Dictionary<string, List<MainRebarGroupModel>> GroupMainRebar(Document doc)
        {
            Dictionary<string, List<FamilyInstance>> columnListMap = Utilities.GetColumnListMapByGridName(doc);

            Dictionary<string, List<MainRebarGroupModel>> groupMap = new Dictionary<string, List<MainRebarGroupModel>>();

            foreach (KeyValuePair<string, List<FamilyInstance>> item in columnListMap)
            {
                MainRebarGridLocationModel gridLocationModel = new MainRebarGridLocationModel(item.Key, item.Value);

                if (!groupMap.ContainsKey(gridLocationModel.Mark))
                {
                    MainRebarGroupModel groupModel = new MainRebarGroupModel();
                    groupModel.GridLocationList = new List<MainRebarGridLocationModel>();
                    groupModel.GridLocationList.Add(gridLocationModel);

                    groupMap.Add(gridLocationModel.Mark, new List<MainRebarGroupModel>() { groupModel });
                }
                else
                {
                    bool bFound = false;
                    for (int i = 0; i < groupMap[gridLocationModel.Mark].Count; i++)
                    {
                        if (groupMap[gridLocationModel.Mark][i].GridLocationList.First().IsSameGroup(gridLocationModel))
                        {
                            groupMap[gridLocationModel.Mark][i].GridLocationList.Add(gridLocationModel);
                            bFound = true;
                            break;
                        }
                    }
                    if (!bFound)
                    {
                        MainRebarGroupModel groupModel = new MainRebarGroupModel();
                        groupModel.GridLocationList = new List<MainRebarGridLocationModel>();
                        groupModel.GridLocationList.Add(gridLocationModel);
                        groupMap[gridLocationModel.Mark].Add(groupModel);
                    }
                }
            }
            return groupMap;
        }
    }
}
