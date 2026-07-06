using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FsrpcDiagram.ColumnKeyPlan.Updater
{
    class DetailComponentUpdater : IUpdater
    {
        UpdaterId _uid;

        public DetailComponentUpdater(AddInId id)
        {
            _uid = new UpdaterId(id, new Guid("26049B5D-5B47-48CE-912A-2167801E429B"));
        }

        public void Execute(UpdaterData data)
        {
            if (App.thisApp.IsCreatingKeyPlanView)
                return;


            Document doc = data.GetDocument();

            List<ElementId> ids = data.GetModifiedElementIds().ToList();

            foreach (ElementId id in ids)
            {
                FamilyInstance instance = doc.GetElement(id) as FamilyInstance;
                if (instance == null)
                    continue;

                // キープランファミリか
                if (instance.Symbol.FamilyName == Const.KEYPLAN_COLUMN_FAMILYNAME)
                {
                    // リンク構造柱を取得
                    int linkid = int.Parse(instance.LookupParameter(Const.KEYPLAN_PARAM_LINKCOLUMNID).AsString());
                    ElementId elemId = new ElementId(linkid);
                    Element column = doc.GetElement(elemId);
                    if (column == null)
                        continue;

                    // 打設方向検討中
                    string typeName = instance.Symbol.Name;

                    if (typeName == Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTTOP)
                        Utilities.SetParameter(column, Const.COLUMN_PARAM_CASTDIRECTION, Const.COLUMN_PARAMVAL_CASTDIRECTION_TOP);
                    else if (typeName == Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTBOTTOM)
                        Utilities.SetParameter(column, Const.COLUMN_PARAM_CASTDIRECTION, Const.COLUMN_PARAMVAL_CASTDIRECTION_BOTTOM);
                    else if (typeName == Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTLEFT)
                        Utilities.SetParameter(column, Const.COLUMN_PARAM_CASTDIRECTION, Const.COLUMN_PARAMVAL_CASTDIRECTION_LEFT);
                    else if (typeName == Const.KEYPLAN_COLUMN_FAMILYTYPE_CASTRIGHT)
                        Utilities.SetParameter(column, Const.COLUMN_PARAM_CASTDIRECTION, Const.COLUMN_PARAMVAL_CASTDIRECTION_RIGHT);

                    // コーナーガード設定
                    Utilities.SetParameter(column, Const.COLUMN_PARAM_CORNER_LEFTTOP, instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTTOP).AsInteger());
                    Utilities.SetParameter(column, Const.COLUMN_PARAM_CORNER_RIGHTTOP, instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTTOP).AsInteger());
                    Utilities.SetParameter(column, Const.COLUMN_PARAM_CORNER_LEFTBOTTOM, instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_LEFTBOTTOM).AsInteger());
                    Utilities.SetParameter(column, Const.COLUMN_PARAM_CORNER_RIGHTBOTTOM, instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_RIGHTBOTTOM).AsInteger());

                    // コーナーガード高さ
                    Utilities.SetParameter(column, Const.KEYPLAN_PARAM_CORNER_HEIGHT, instance.LookupParameter(Const.KEYPLAN_PARAM_CORNER_HEIGHT).AsDouble());

                    // 上下に分割ONか
                    bool bSplit = instance.LookupParameter(Const.KEYPLAN_PARAM_COLUMNSPLIT).AsInteger() == 1;
                    string pcname = instance.LookupParameter(Const.KEYPLAN_PARAM_PCNAME).AsString();

                    Utilities.SetParameter(instance, Const.KEYPLAN_PARAM_PCNAME_TAG, bSplit ?
                        ColumnUtilities.GetPcNameTop(column as FamilyInstance) + " " + ColumnUtilities.DefinePcNameBottom(column as FamilyInstance) : pcname);

                    // 上下分割情報
                    Utilities.SetParameter(column, Const.KEYPLAN_PARAM_COLUMNSPLIT, bSplit ? 1 : 0);
                    Utilities.SetParameter(column, Const.KEYPLAN_PARAM_SPLITHEIGHT, instance.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble());
                }

            }


        }

        public string GetAdditionalInformation()
        {
            return GetUpdaterName();
        }

        public ChangePriority GetChangePriority()
        {
            return ChangePriority.FreeStandingComponents;
        }

        public UpdaterId GetUpdaterId()
        {
            return _uid;
        }

        public string GetUpdaterName()
        {
            return nameof(DetailComponentUpdater);
        }
    }
}
