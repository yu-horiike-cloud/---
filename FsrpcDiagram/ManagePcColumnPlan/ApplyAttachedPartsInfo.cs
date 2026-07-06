using Autodesk.Revit.DB;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using APP = Autodesk.Revit.ApplicationServices.Application;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    /// <summary>
    /// 先付部品登録画面＞適用ボタン押下処理クラス
    /// </summary>
    class ApplyAttachedPartsInfo
    {
        /// <summary>
        /// 先付部品設定画面ハンドラ
        /// </summary>
        IntPtr _parentDlg;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="parentDlg"></param>
        public ApplyAttachedPartsInfo(IntPtr parentDlg)
        {
            _parentDlg = parentDlg;
        }

        public bool Execute(Document doc, APP app, List<AttachedPartModel> attahcedPartsList, OperationFlagModel opFlag)
        {
            // ファミリファイルがすべてあるか
            if (!CheckIfAllFamilyFileExist(attahcedPartsList, out string err))
            {
                Utilities.ShowErrorMessage(
                    string.Format(Properties.Resources.ERRMSG_ATTACHEDPARTS_FAMILYFILENOTEXIST, err),
                    _parentDlg);
                return false;
            }


            // 構造モデルにファミリロード
            Utilities.SetStatusText(Properties.Resources.STATUS_SETATTACHEDPARTS_CONSTMODEL);
            if (!LoadAttachedPartsFamily(doc, attahcedPartsList, opFlag))
                return false;


            // 部材図テンプレートにロード
            Utilities.SetStatusText(Properties.Resources.STATUS_SETATTACHEDPARTS_TEMPMODEL);
            if (!UpdateTemplateFile(doc, app, attahcedPartsList))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// ファミリがすべて存在するか確認
        /// </summary>
        /// <param name="attachedPartsList"></param>
        /// <param name="err"></param>
        /// <returns></returns>
        bool CheckIfAllFamilyFileExist(List<AttachedPartModel> attachedPartsList, out string err)
        {
            err = string.Empty;

            foreach (AttachedPartModel attachedPartModel in attachedPartsList)
            {
                if (!File.Exists(attachedPartModel.Path))
                {
                    err = attachedPartModel.FamilyName;
                    return false;
                }

                if (attachedPartModel.FittingImagePath != string.Empty &&
                    !File.Exists(attachedPartModel.FittingImagePath))
                {
                    err = attachedPartModel.FittingImageFamilyName;
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 部材図テンプレート作成
        /// 先付部品ファミリロード
        /// </summary>
        /// <param name="doc"></param>
        /// <returns></returns>
        bool UpdateTemplateFile(Document doc, APP app, List<AttachedPartModel> attahcedPartsList)
        {
            bool bCreate = false;
            try
            {
                string tempFileName = FileManager.GetPcColumnPlanTemplateForPrj(doc.PathName);
                //if (!File.Exists(tempFileName))		// 常に上書き
                {
                    // フォルダは有るか
                    string folder = Path.GetDirectoryName(tempFileName);
                    if (!Directory.Exists(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }
                    // 元テンプレートからコピー
                    File.Copy(FileManager.GetPcColumnPlanTemplate(), tempFileName, true);

                    bCreate = true;
                }

                // プロジェクト用テンプレートファイル
                Document tempDoc = app.OpenDocumentFile(tempFileName);

                using (TransactionGroup tg = new TransactionGroup(tempDoc, Properties.Resources.TRANS_CREATE_TEMPPCCOLUMNPLAN))
                {
                    tg.Start();
                    // 先付部品ファミリロード
                    if (!LoadAttachedPartsFamily(tempDoc, attahcedPartsList, null, true))
                    {
                        tg.RollBack();
                        tempDoc.Close(false);
                        return false;
                    }

                    // 初回作成時は通芯の数・名称更新
                    if (bCreate)
                    {
                        // 構造柱が存在する通芯取得
                        List<Grid> xGridList = Utilities.GetGridList(doc, true, true);
                        List<Grid> yGridList = Utilities.GetGridList(doc, false, true);

                        // 通芯名称と数更新
                        // キープラン用構造柱も不要分削除
                        string projectName = doc.ProjectInformation.Name;
                        if (UpdateGridAndColumn(tempDoc, projectName, xGridList, yGridList) == false)
                        {
                            tg.RollBack();
                            tempDoc.Close(false);
                            return false;
                        }
                    }

                    // 親子関係設定
                    App.thisApp.FsrpcRelDiagram.SetFsrpcRelDiagram(tempDoc, false, doc.PathName, null);


                    tg.Assimilate();
                }
                tempDoc.Close(true);
                FileManager.DeleteAllBackupRvts(tempFileName);
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message, _parentDlg);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 通芯名称と数更新
        /// キープラン用構造柱も不要分削除
        /// </summary>
        /// <param name="tempDoc"></param>
        /// <param name="xGridList"></param>
        /// <param name="yGridList"></param>
        /// <returns></returns>
        bool UpdateGridAndColumn(Document tempDoc, string projectName, List<Grid> xGridList, List<Grid> yGridList)
        {

            try
            {
                using (Transaction t = new Transaction(tempDoc, Properties.Resources.TRANS_CREATE_TEMPPCCOLUMNPLAN))
                {
                    t.Start();

                    tempDoc.ProjectInformation.Name = projectName;

                    // テンプレートに存在するキープラン用の通芯をすべて取得
                    List<Grid> xGridListTemp = Utilities.GetGridListByNameRegex(tempDoc, true, Const.PCCOLUMNPLAN_TEMP_GRID_KEY_NAME_REGEX);
                    List<Grid> yGridListTemp = Utilities.GetGridListByNameRegex(tempDoc, false, Const.PCCOLUMNPLAN_TEMP_GRID_KEY_NAME_REGEX);

                    // キープラン用構造柱インスタンスをすべて取得
                    List<FamilyInstance> keyColumnList = Utilities.GetPCColumnPlanKeyplanColumnList(tempDoc);

                    // 名称変更
                    for (int i = 0; i < xGridList.Count; i++)
                        xGridListTemp[i].Name = xGridList[i].Name;

                    for (int i = 0; i < yGridList.Count; i++)
                        yGridListTemp[i].Name = yGridList[i].Name;

                    // 削除対象の要素
                    List<ElementId> idsToDelete = new List<ElementId>();
                    for (int i = xGridList.Count; i < xGridListTemp.Count; i++)
                    {
                        // 通芯
                        idsToDelete.Add(xGridListTemp[i].Id);

                        // 削除対象の通芯上に配置されているキープラン用構造柱を削除
                        List<FamilyInstance> columnsToDelete = keyColumnList.FindAll(x => Utilities.IsColumnOnGrid(x, xGridListTemp[i].Name)).ToList();
                        idsToDelete.AddRange((from FamilyInstance instance in columnsToDelete select instance.Id).ToList());

                    }
                    for (int i = yGridList.Count; i < yGridListTemp.Count; i++)
                    {
                        // 通芯
                        idsToDelete.Add(yGridListTemp[i].Id);

                        // 削除対象の通芯上に配置されているキープラン用構造柱を削除
                        // X軸沿いで重複していないもののみ削除対象に追加
                        List<FamilyInstance> columnsToDelete = keyColumnList.FindAll(
                            x => Utilities.IsColumnOnGrid(x, yGridListTemp[i].Name) &&
                            idsToDelete.FindIndex(y => y.IntegerValue == x.Id.IntegerValue) < 0).ToList();
                        idsToDelete.AddRange((from FamilyInstance instance in columnsToDelete select instance.Id).ToList());
                    }
                    tempDoc.Delete(idsToDelete);

                    t.Commit();

                    t.Start();

                    // 通芯間隔を更新
                    // 構造モデルの通芯間隔から縮尺を決定
                    double xGridRangeSrc = (xGridList.Last().Curve as Line).Origin.Y - (xGridList.First().Curve as Line).Origin.Y;
                    double yGridRangeSrc = (yGridList.Last().Curve as Line).Origin.X - (yGridList.First().Curve as Line).Origin.X;

                    double multiple = Math.Min(
                        UnitUtils.ConvertToInternalUnits(Const.PCCOLUMNPLAN_TEMP_GRID_RANGE_Y_MILLI, UnitTypeId.Millimeters) / xGridRangeSrc,
                        UnitUtils.ConvertToInternalUnits(Const.PCCOLUMNPLAN_TEMP_GRID_RANGE_X_MILLI, UnitTypeId.Millimeters) / yGridRangeSrc);

                    XYZ x0Pos = (xGridListTemp[0].Curve as Line).Origin;
                    XYZ x0SrcPos = (xGridList[0].Curve as Line).Origin;
                    for (int i = 1; i < xGridList.Count; i++)
                    {
                        XYZ diffToX0 = x0Pos - (xGridListTemp[i].Curve as Line).Origin;
                        double y = (xGridList[i].Curve as Line).Origin.Y - x0SrcPos.Y;
                        ElementTransformUtils.MoveElement(tempDoc, xGridListTemp[i].Id, new XYZ(0, diffToX0.Y + y * multiple, 0d));
                    }

                    XYZ y0Pos = (yGridListTemp[0].Curve as Line).Origin;
                    XYZ y0SrcPos = (yGridList[0].Curve as Line).Origin;
                    for (int i = 1; i < yGridList.Count; i++)
                    {
                        XYZ diffToY0 = y0Pos - (yGridListTemp[i].Curve as Line).Origin;
                        double x = (yGridList[i].Curve as Line).Origin.X - y0SrcPos.X;
                        ElementTransformUtils.MoveElement(tempDoc, yGridListTemp[i].Id, new XYZ(diffToY0.X + x * multiple, 0, 0));
                    }

                    t.Commit();

                    View keyplanView = Utilities.GetViewByName(tempDoc, Const.PCCOLUMNPLAN_VIEWPLANNAME_KEYPLAN);
                    t.Start();

                    // 通芯のトリミング
                    double oldXGridXMin = 0, oldXGridXMax = 0, oldXGridYMin = 0, oldXGridYMax = 0
                        , oldYGridXMin = 0, oldYGridXMax = 0, oldYGridYMin = 0, oldYGridYMax = 0;
                    for (int i = 0; i < xGridList.Count; i++)
                    {
                        Grid xGrid = xGridListTemp[i];
                        DatumPlane datum = tempDoc.GetElement(xGrid.Id) as DatumPlane;
                        Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                        bool isXDir = Utilities.IsNearlyEqual((gdCrv as Line).Direction, XYZ.BasisX);
                        XYZ min = gdCrv.GetEndPoint(isXDir ? 0 : 1);
                        XYZ max = gdCrv.GetEndPoint(isXDir ? 1 : 0);
                        oldXGridXMin = i == 0 ? min.X : Math.Min(oldXGridXMin, min.X);
                        oldXGridXMax = i == 0 ? max.X : Math.Max(oldXGridXMax, max.X);
                        if (i == 0)
                            oldXGridYMin = min.Y;
                        if (i == xGridList.Count - 1)
                            oldXGridYMax = min.Y;
                    }
                    for (int i = 0; i < yGridList.Count; i++)
                    {
                        Grid yGrid = yGridListTemp[i];
                        DatumPlane datum = tempDoc.GetElement(yGrid.Id) as DatumPlane;
                        Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                        bool isYDir = Utilities.IsNearlyEqual((gdCrv as Line).Direction, XYZ.BasisY);
                        XYZ min = gdCrv.GetEndPoint(isYDir ? 0 : 1);
                        XYZ max = gdCrv.GetEndPoint(isYDir ? 1 : 0);
                        oldYGridYMin = i == 0 ? min.Y : Math.Min(oldYGridYMin, min.Y);
                        oldYGridYMax = i == 0 ? max.Y : Math.Max(oldYGridYMax, max.Y);
                        if (i == 0)
                            oldYGridXMin = min.X;
                        if (i == yGridList.Count - 1)
                            oldYGridXMax = min.X;
                    }
                    double leftDistance = Math.Abs(oldXGridXMin - oldYGridXMin);
                    double rightDistance = Math.Abs(oldXGridXMax - oldYGridXMax);
                    double topDistance = Math.Abs(oldXGridYMax - oldYGridYMax);
                    double btmDistance = Math.Abs(oldXGridYMin - oldYGridYMin);
                    double newXGridXMin = oldXGridXMin, newXGridXMax = oldXGridXMax
                        , newXGridYMin = oldXGridYMin, newXGridYMax = oldXGridYMax
                        , newYGridXMin = oldYGridXMin, newYGridXMax = oldYGridXMax
                        , newYGridYMin = oldYGridYMin, newYGridYMax = oldYGridYMax;
                    if (leftDistance > Const.GRID_DISTANCE)
                        newXGridXMin = oldYGridXMin - Math.Min(rightDistance, Const.GRID_DISTANCE);
                    if (rightDistance > Const.GRID_DISTANCE)
                        newXGridXMax = oldYGridXMax + Math.Min(leftDistance, Const.GRID_DISTANCE);
                    if (topDistance > Const.GRID_DISTANCE)
                        newYGridYMax = oldXGridYMax + Math.Min(topDistance, Const.GRID_DISTANCE);
                    if (btmDistance > Const.GRID_DISTANCE)
                        newYGridYMin = oldXGridYMin - Math.Min(btmDistance, Const.GRID_DISTANCE);
                    bool needAdjust = false;
                    if (Utilities.IsNearlyEqual(oldXGridXMin, newXGridXMin) == false
                        || Utilities.IsNearlyEqual(oldXGridXMax, newXGridXMax) == false)
                    {
                        needAdjust = true;
                        for (int i = 0; i < xGridList.Count; i++)
                        {
                            Grid xGrid = xGridListTemp[i];
                            DatumPlane datum = tempDoc.GetElement(xGrid.Id) as DatumPlane;
                            Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                            Line line = gdCrv as Line;
                            bool isXDir = Utilities.IsNearlyEqual(line.Direction, XYZ.BasisX);
                            XYZ min = gdCrv.GetEndPoint(isXDir ? 0 : 1);
                            XYZ max = gdCrv.GetEndPoint(isXDir ? 1 : 0);
                            Curve curve = Line.CreateBound(
                                isXDir ? new XYZ(newXGridXMin, min.Y, min.Z) : new XYZ(newXGridXMax, max.Y, max.Z)
                                , isXDir ? new XYZ(newXGridXMax, max.Y, max.Z) : new XYZ(newXGridXMin, min.Y, min.Z));
                            if (xGrid.GetDatumExtentTypeInView(isXDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView) != DatumExtentType.ViewSpecific)
                                xGrid.SetDatumExtentType(isXDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView, DatumExtentType.ViewSpecific);
                            xGrid.SetCurveInView(DatumExtentType.ViewSpecific, keyplanView, curve);
                        }
                    }
                    if (Utilities.IsNearlyEqual(oldYGridYMin, newYGridYMin) == false
                        || Utilities.IsNearlyEqual(oldYGridYMax, newYGridYMax) == false)
                    {
                        needAdjust = true;
                        for (int i = 0; i < yGridList.Count; i++)
                        {
                            Grid yGrid = yGridListTemp[i];
                            DatumPlane datum = tempDoc.GetElement(yGrid.Id) as DatumPlane;
                            Curve gdCrv = datum.GetCurvesInView(DatumExtentType.ViewSpecific, keyplanView).First();
                            Line line = gdCrv as Line;
                            bool isYDir = Utilities.IsNearlyEqual(line.Direction, XYZ.BasisY);
                            XYZ min = gdCrv.GetEndPoint(isYDir ? 0 : 1);
                            XYZ max = gdCrv.GetEndPoint(isYDir ? 1 : 0);
                            Curve curve = Line.CreateBound(
                                isYDir ? new XYZ(min.X, newYGridYMin, min.Z) : new XYZ(max.X, newYGridYMax, max.Z)
                                , isYDir ? new XYZ(max.X, newYGridYMax, max.Z) : new XYZ(min.X, newYGridYMin, min.Z));
                            if (yGrid.GetDatumExtentTypeInView(isYDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView) != DatumExtentType.ViewSpecific)
                                yGrid.SetDatumExtentType(isYDir ? DatumEnds.End0 : DatumEnds.End1, keyplanView, DatumExtentType.ViewSpecific);
                            yGrid.SetCurveInView(DatumExtentType.ViewSpecific, keyplanView, curve);
                        }
                    }
                    if (needAdjust)
                    {
                        keyplanView.CropBox = new BoundingBoxXYZ()
                        {
                            Min = new XYZ(newXGridXMin - Const.GRID_DISTANCE, newYGridYMin - Const.GRID_DISTANCE, 0),
                            Max = new XYZ(newXGridXMax + Const.GRID_DISTANCE, newYGridYMax + Const.GRID_DISTANCE, 0),
                        };
                        keyplanView.CropBoxActive = true;
                        keyplanView.CropBoxVisible = true;
                        ViewSheet sheet = Utilities.GetViewByName(tempDoc, Const.PCCOLUMNPLAN_SHEETNAME) as ViewSheet;
                        Viewport vp = Utilities.GetViewportOfView(tempDoc, Properties.Resources.NAME_VIEWPORT_TYPENAME_NOTITLE, keyplanView, sheet);
                        if (vp != null)
                        {
                            ///*
                            Outline outline = vp.GetBoxOutline();
                            XYZ min = outline.MinimumPoint;
                            XYZ max = outline.MaximumPoint;
                            /*
                            Element titleBlock = Utilities.GetTitleBlock(tempDoc, sheet);
                            double oldWidth = titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_WIDTH).AsDouble();
                            double newWidth = max.X - min.X;
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_WIDTH).Set(newWidth);
                            titleBlock.LookupParameter(Const.TITLEBLOCK_PARAM_HEIGHT)?.Set(max.Y - min.Y);                            
                            if (titleBlock.Pinned)
                                titleBlock.Pinned = false;
                            ElementTransformUtils.MoveElement(tempDoc, titleBlock.Id, new XYZ(newWidth, 0, 0));
                            titleBlock.Pinned = true;
                            //*/
                            ///*
                            if (vp.Pinned)
                                vp.Pinned = false;
                            ElementTransformUtils.MoveElement(tempDoc, vp.Id
                                , new XYZ(Const.KEYPLAN_BOTTOMRIGHT_POSITION.X - max.X
                                , Const.KEYPLAN_BOTTOMRIGHT_POSITION.Y - min.Y
                                , 0));
                            vp.Pinned = true;
                            //*/
                        }
                    }
                    t.Commit();
                }
            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message, _parentDlg);
                return false;
            }

            return true;
        }


        /// <summary>
        /// Revitモデルに先付部品ファミリロード
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="attahcedPartsList"></param>
        /// <returns></returns>
        bool LoadAttachedPartsFamily(Document doc, List<AttachedPartModel> attahcedPartsList, OperationFlagModel opFlag, bool isPcColumnTemp = false)
        {
            int insertFittingCnt = 0;
            using (TransactionGroup tg = new TransactionGroup(doc, Properties.Resources.TRANS_SET_ATTACHEDPARTS))
            {
                tg.Start();

                try
                {
                    foreach (AttachedPartModel attachedPartModel in attahcedPartsList)
                    {
                        Utilities.LoadFamily(doc, attachedPartModel.Path, true);

                        // ロード済みか確認
                        if (Utilities.GetLoadedFamilySymbol(doc,
                            attachedPartModel.AttachedType == Const.ATTACHEDPARTS_TYPE.CONDUCTOR ? BuiltInCategory.OST_ElectricalEquipment : BuiltInCategory.OST_GenericModel,
                            attachedPartModel.FamilyName,
                            attachedPartModel.TypeName) == null)
                        {
                            // 読み込みできなかった
                            tg.RollBack();
                            Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_SETATTACHEDPARTS_FAMILYTYPE_FAILEDLOAD, attachedPartModel.FamilyName, attachedPartModel.TypeName));

                            return false;
                        }


                        if (attachedPartModel.FittingImagePath != string.Empty)
                        {
                            if (Utilities.LoadFamily(doc, attachedPartModel.FittingImagePath, true) == null)
                            {
                                // 納まり図がロードできなかった場合は、納まり図更新処理でエラーになるはず
                                //// 読み込みできなかった
                                //tg.RollBack();
                                //return false;
                            }

                            if (isPcColumnTemp)
                            {
                                // 部材図テンプレートなら納まり図を配置する
                                if (!PlaceFittingImageView(doc, attachedPartModel, ref insertFittingCnt))
                                {
                                    tg.RollBack();
                                    return false;
                                }
                            }
                        }
                    }

                    // 先付部品情報保存
                    FsrpcConstructionData fsrpcConstructionData = App.thisApp.FsrpcConstructionData;
                    fsrpcConstructionData.SetAttachedPartsInfo(doc, attahcedPartsList);

                    if (!isPcColumnTemp && opFlag != null)
                    {
                        opFlag.RegisterAttach = true;
                        App.thisApp.FsrpcOperationFlag.SetOperationFlag(doc, opFlag);
                    }

                    tg.Assimilate();
                }
                catch (Exception e)
                {
                    tg.RollBack();
                    Utilities.ShowExceptionMessage(e.Message, _parentDlg);
                    return false;
                }
            }
            return true;
        }

        bool PlaceFittingImageView(Document doc, AttachedPartModel attachedPartModel, ref int insertFittingCnt)
        {
            using (Transaction t = new Transaction(doc, Properties.Resources.TRANS_SET_ATTACHEDPARTS))
            {
                t.Start();

                try
                {
                    FamilySymbol attachedSymbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_GenericModel, attachedPartModel.FamilyName, attachedPartModel.TypeName);

                    FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(doc, BuiltInCategory.OST_DetailComponents, attachedPartModel.FittingImageFamilyName);
                    View view;

                    // コーナーガードなら配置済みの製図ビューの納まり図を変更
                    if (attachedPartModel.AttachedType == Const.ATTACHEDPARTS_TYPE.CORNERGUARD)
                    {
                        view = Utilities.GetViewByName(doc, Const.PCCOLUMNPLAN_TEMP_CORNERGUARD_FITTINGIMAGE_VIEWNAME);
                    }
                    // インサートなら新規で作成→配置する
                    else if (attachedPartModel.AttachedType == Const.ATTACHEDPARTS_TYPE.INSERT)
                    {
                        View viewTemp = Utilities.GetViewByName(doc, Const.PCCOLUMNPLAN_TEMP_INSERT_FITTINGIMAGE_VIEWNAME);
                        view = doc.GetElement(viewTemp.Duplicate(ViewDuplicateOption.WithDetailing)) as View;
                        view.Name = string.Format(Const.PCCOLUMNPLAN_INSERT_FITTINGIMAGE_VIEWNAME, attachedSymbol.LookupParameter(Const.ATTACHEDPARTS_PARAM_NAME).AsString());

                    }
                    else
                    {
                        // 来ないはず
                        t.RollBack();
                        return false;
                    }

                    // ビューに配置済みの詳細項目カテゴリファミリ
                    List<Element> elemList = Utilities.GetElementListOnView(doc, view, BuiltInCategory.OST_DetailComponents);
                    if (elemList == null || elemList.Count == 0)
                    {
                        t.RollBack();
                        return false;
                    }
                    FamilyInstance fitting = elemList.First() as FamilyInstance;

                    fitting.ChangeTypeId(symbol.Id);


                    // インサートなら表示名称を変更して、シートに配置する
                    if (attachedPartModel.AttachedType == Const.ATTACHEDPARTS_TYPE.INSERT)
                    {
                        elemList = Utilities.GetElementListOnView(doc, view, BuiltInCategory.OST_TextNotes);
                        TextNote titleTextNote = elemList.Find(x => (x as TextNote).Text.StartsWith(Const.PCCOLUMNPLAN_TEMP_INSERT_FITTINGIMAGE_TEXT)) as TextNote;
                        if (titleTextNote != null)
                            titleTextNote.Text = view.Name;

                        ElementType viewportType = Utilities.GetViewportTypeByName(doc, Properties.Resources.NAME_VIEWPORT_TYPENAME_NOTITLE);
                        ViewSheet sheet = Utilities.GetViewByName(doc, Const.PCCOLUMNPLAN_SHEETNAME) as ViewSheet;
                        Viewport viewport = Viewport.Create(doc, sheet.Id, view.Id, GetInsertFittinViewportLocation(insertFittingCnt++));

                        if (viewportType != null && viewport.GetTypeId() != viewportType.Id)
                        {
                            viewport.ChangeTypeId(viewportType.Id);
                        }
                    }
                    t.Commit();
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message, _parentDlg);
                    return false;
                }
            }
            return true;
        }

        XYZ GetInsertFittinViewportLocation(int cnt)
        {
            return new XYZ(cnt * Const.PCCOLUMNPLAN_INSERT_FITTINGIMAGE_INTERVAL, 0, 0);

        }
    }
}
