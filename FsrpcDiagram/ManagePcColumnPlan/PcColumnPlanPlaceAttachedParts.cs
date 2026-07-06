using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.ManagePcColumnPlan
{
    class PcColumnPlanPlaceAttachedParts : PcColumnPlanOpeationBase
    {
        Document _doc;
        Level _baseLevel;           // 下階
        Level _baseElementLevel;    // 下端決定した要素のレベル
        Level _topLevel;            // 上階

        double _concreteHeight;

        List<PlanarFace> _columnFaces;

        string PHASENAME_TO_PLACE = "フェーズ 1";
        ElementId _phaseId;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="doc"></param>
        public PcColumnPlanPlaceAttachedParts(Document doc, Level baseLevel, Level baseElementLevel, Level topLevel) : base(doc)
        {
            _doc = doc;
            _columnFaces = ColumnUtilities.GetColumnFaces(_column);

            _baseLevel = baseLevel;
            _baseElementLevel = baseElementLevel;
            _topLevel = topLevel;           // 登録済み先付部品一覧取得

            _phaseId = Utilities.GatPhaseIdByName(doc, PHASENAME_TO_PLACE);

        }

        /// <summary>
        /// 先付部品配置
        /// </summary>
        /// <param name="columnLeader">部材図グループのリーダー柱</param>
        /// <param name="convertInsertList"></param>
        /// <param name="convertConductorData"></param>
        /// <param name="bUpdate"></param>
        /// <returns></returns>
        public bool PlaceAttachedParts(
            PcColumnPlanGroupSaveModel group,
            PcColumnPlanColumnModel columnLeader,
            RevisionDataViewModel revData,
            out List<EditInsertViewModel> convertInsertList,
            out EditConductorViewModel convertConductorData,
            bool bUpdate = false)
        {
            //_castDirection = columnLeader.CastDirection;

            convertInsertList = null;
            convertConductorData = null;
            List<EditInsertViewModel> existedInsertList = null;
            EditConductorViewModel existedConductor = null;

            _concreteHeight = ColumnUtilities.GetHeight(columnLeader.Column);

            if (bUpdate)
            {
                // 配置済みの先付部品を一旦すべて削除
                if (!DeletePlacedInsertAndConductor(ref existedInsertList, ref existedConductor))
                    return false;
            }

            if (!PlaceInsert(columnLeader.PlacedInsertList, columnLeader.CastDirection, out convertInsertList))
                return false;

            if (!PlaceConductor(columnLeader, columnLeader.PlacedConductorData, columnLeader.CastDirection, out convertConductorData))
                return false;

            CompareInsertList(group, existedInsertList, convertInsertList, revData);
            CompareConductor(group, existedConductor, convertConductorData, revData);

            // 情報保存
            App.thisApp.FsrpcColumnData.SetInsertData(_doc, _column, convertInsertList);
            App.thisApp.FsrpcColumnData.SetConductorData(_doc, _column, convertConductorData);
            return true;
        }

        public void CompareInsertList(PcColumnPlanGroupSaveModel group, List<EditInsertViewModel> oldInsertList, List<EditInsertViewModel> newInsertList, RevisionDataViewModel revData)
        {
            if (group == null || revData == null)
                return;
            if (oldInsertList == null)
            {
                if (newInsertList != null && newInsertList.Count > 0)
                {
                    if (group.HistoryPart == null)
                        group.HistoryPart = new HistoryPartData();
                    group.HistoryPart.IsInsertAdded = true;
                    foreach (EditInsertViewModel insert in newInsertList)
                    {
                        if (!group.HistoryPart.AddedInsertNo.Contains(insert.AttachedPartsNo))
                            group.HistoryPart.AddedInsertNo.Add(insert.AttachedPartsNo);
                    }
                }
            }
            else if (newInsertList == null || newInsertList.Count == 0)
            {
                if (group.HistoryPart == null)
                    group.HistoryPart = new HistoryPartData();
                group.HistoryPart.IsInsertDeleted = true;
                foreach (EditInsertViewModel insert in oldInsertList)
                {
                    if (!group.HistoryPart.DeletedInsertNo.Contains(insert.AttachedPartsNo))
                        group.HistoryPart.DeletedInsertNo.Add(insert.AttachedPartsNo);
                }
            }
            else
            {
                List<EditInsertViewModel> addedList = newInsertList.FindAll(x => oldInsertList.Find(y => y.AttachedPartsNo == x.AttachedPartsNo) == null);
                List<EditInsertViewModel> deletedList = oldInsertList.FindAll(x => newInsertList.Find(y => y.AttachedPartsNo == x.AttachedPartsNo) == null);
                List<EditInsertViewModel> changedList = newInsertList.FindAll(x => oldInsertList.Find(y => y.AttachedPartsNo == x.AttachedPartsNo) != null);
                if (addedList.Count > 0)
                {
                    if (group.HistoryPart == null)
                        group.HistoryPart = new HistoryPartData();
                    group.HistoryPart.IsInsertAdded = true;
                    foreach (EditInsertViewModel insert in addedList)
                    {
                        if (!group.HistoryPart.AddedInsertNo.Contains(insert.AttachedPartsNo))
                            group.HistoryPart.AddedInsertNo.Add(insert.AttachedPartsNo);
                    }
                }
                if (deletedList.Count > 0)
                {
                    if (group.HistoryPart == null)
                        group.HistoryPart = new HistoryPartData();
                    group.HistoryPart.IsInsertDeleted = true;
                    foreach (EditInsertViewModel insert in deletedList)
                    {
                        if (!group.HistoryPart.DeletedInsertNo.Contains(insert.AttachedPartsNo))
                            group.HistoryPart.DeletedInsertNo.Add(insert.AttachedPartsNo);
                    }
                }
                if (changedList.Count > 0)
                {
                    foreach (EditInsertViewModel insert in changedList)
                    {
                        bool isFound = false;
                        List<EditInsertViewModel> compareList = oldInsertList.FindAll(x => x.AttachedPartsNo == insert.AttachedPartsNo);
                        foreach (EditInsertViewModel compare in compareList)
                        {
                            if (insert.IsSame(compare))
                            {
                                isFound = true;
                                break;
                            }
                        }
                        if (!isFound)
                        {
                            if (group.HistoryPart == null)
                                group.HistoryPart = new HistoryPartData();
                            group.HistoryPart.IsInsertUpdated = true;
                            if (!group.HistoryPart.UpdatedInsertNo.Contains(insert.AttachedPartsNo))
                                group.HistoryPart.UpdatedInsertNo.Add(insert.AttachedPartsNo);
                        }
                    }
                }
            }
        }

        public void CompareConductor(PcColumnPlanGroupSaveModel group, EditConductorViewModel oldConductor, EditConductorViewModel newConductor, RevisionDataViewModel revData)
        {
            if (group == null || revData == null)
                return;
            if (oldConductor == null)
            {
                if (newConductor != null)
                {
                    if (group.HistoryPart == null)
                        group.HistoryPart = new HistoryPartData();
                    group.HistoryPart.IsConductorAdded = true;
                }
            }
            else if (newConductor == null)
            {
                if (group.HistoryPart == null)
                    group.HistoryPart = new HistoryPartData();
                group.HistoryPart.IsConductorDeleted = true;
            }
            else if (!oldConductor.IsSame(newConductor))
            {
                if (group.HistoryPart == null)
                    group.HistoryPart = new HistoryPartData();
                group.HistoryPart.IsConductorUpdated = true;
            }
        }

        /// <summary>
        /// 配置済み先付け部品・避雷導線用電線の削除
        /// </summary>
        /// <returns>true：成功、false：失敗</returns>
        bool DeletePlacedInsertAndConductor(ref List<EditInsertViewModel> insertList, ref EditConductorViewModel conductorData)
        {
            List<ElementId> delIds = new List<ElementId>();
            insertList = App.thisApp.FsrpcColumnData.GetInsertData(_doc, _column);
            if (insertList != null)
            {
                foreach (EditInsertViewModel insertData in insertList)
                {
                    foreach (int id in insertData.ElementIdList)
                    {
                        ElementId eleId = new ElementId(id);
                        Element ele = _doc.GetElement(eleId);
                        if (ele != null)
                        {
                            delIds.Add(eleId);
                        }
                    }

                }
            }
            conductorData = App.thisApp.FsrpcColumnData.GetConductorData(_doc, _column);
            if (conductorData != null)
            {
                ElementId eleId = new ElementId(conductorData.ElementIdList.First());
                Element ele = _doc.GetElement(eleId);
                if (ele != null)
                    delIds.Add(eleId);
            }

            if (delIds.Count > 0)
            {
                // 削除対象のインサートを参照している寸法を検索
                delIds.AddRange(GetDimensionsRefersToInserts(delIds));

                using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_INSERT))
                {
                    try
                    {
                        t.Start();

                        _doc.Delete(delIds);

                        t.Commit();
                    }
                    catch (Exception e)
                    {
                        Utilities.ShowExceptionMessage(e.Message);
                        return false;
                    }
                }
            }

            return true;
        }

        List<ElementId> GetDimensionsRefersToInserts(List<ElementId> insertIdList)
        {
            List<ElementId> dimensionIdList = new List<ElementId>();

            List<Dimension> dimensionList = Utilities.GetDimensionList(_doc).FindAll(x => HasReference(x, insertIdList));
            if (dimensionList.Count > 0)
            {
                dimensionIdList = (from Dimension dim in dimensionList select dim.Id).ToList();
            }

            return dimensionIdList;
        }

        bool HasReference(Dimension dim, List<ElementId> ids)
        {
            foreach (Reference reference in dim.References)
            {
                if (ids.FindIndex(x => x.IntegerValue == reference.ElementId.IntegerValue) >= 0)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// インサート配置
        /// </summary>
        /// <param name="insertList"></param>
        /// <returns></returns>
        bool PlaceInsert(List<EditInsertViewModel> insertList, CASTDIRECTION_TYPE castDirection, out List<EditInsertViewModel> placedInsertDataList)
        {
            placedInsertDataList = new List<EditInsertViewModel>();

            // 配置する情報がない
            if (insertList == null)
                return true;

            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_INSERT))
            {
                try
                {
                    t.Start();

                    foreach (EditInsertViewModel vm in insertList)
                    {
                        vm.ConvertForPcColumnPlan(castDirection);

                        bool bRet = true;
                        FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_GenericModel, vm.FamilyName, vm.TypeName);
                        EditInsertViewModel placedInsertData = null;
                        switch (vm.FaceType)
                        {
                            case (int)ATTACHEDPARTS_FACE_TYPE.TOP:
                            case (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM:
                                bRet = PlaceInsertOnTopBottom(symbol, vm, out placedInsertData);
                                break;
                            case (int)ATTACHEDPARTS_FACE_TYPE.SIDE:
                                bRet = PlaceInsertOnSide(symbol, vm, out placedInsertData);
                                break;
                        }
                        if (!bRet)
                        {
                            return false;
                        }

                        placedInsertDataList.Add(placedInsertData);
                    }
                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }

            return true;
        }


        /// <summary>
        /// 上下面にインサート配置
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="insertData"></param>
        /// <param name="topBottomPlaceType"></param>
        /// <param name="inputData"></param>
        /// <returns></returns>
        bool PlaceInsertOnTopBottom(
            FamilySymbol symbol,
            EditInsertViewModel vm,
            out EditInsertViewModel placedInsertData)
        {
            bool bTop = vm.FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP;

            if (!symbol.IsActive)
                symbol.Activate();

            COLUMN_FACE faceType = bTop ? COLUMN_FACE.TOP : COLUMN_FACE.BOTTOM;
            PlanarFace face = _columnFaces[(int)faceType];
            BoundingBoxUV box = face.GetBoundingBox();
            UV centerUV = (box.Max + box.Min) / 2;
            XYZ center = face.Evaluate(centerUV);

            XYZ normal = face.ComputeNormal(centerUV);
            XYZ refDir = normal.CrossProduct(XYZ.BasisZ);

            List<int> elementIdList = new List<int>();

            XYZ pos = null;
            switch (vm.TopBottomPlaceType)
            {
                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.ONE:
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));
                    break;
                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI:
                    // 右
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));

                    // 左
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.LEFTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir)); ;
                    break;

                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER:
                    // 上
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));
                    // 下
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTBOTTOM);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));
                    break;
                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.FOUR:
                    // 右上
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));

                    // 左上
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.LEFTTOP);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));

                    // 右下
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.RIGHTBOTTOM);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));

                    // 左下
                    pos = GetTopBottomPosition(center, vm.TopBottomInput, TOPBOTTOMPOSITION_TYPE.LEFTBOTTOM);
                    elementIdList.Add(PlaceInsertOnTopBottom(symbol, vm, pos, face, faceType, refDir));
                    break;
            }
            placedInsertData = new EditInsertViewModel();

            placedInsertData.DeepCopy(vm);
            placedInsertData.FamilyName = symbol.FamilyName;
            placedInsertData.TypeName = symbol.Name;
            placedInsertData.AttachedPartsNo = vm.AttachedPartsNo;
            placedInsertData.ElementIdList = elementIdList;

            return true;
        }

        enum TOPBOTTOMPOSITION_TYPE
        {
            RIGHTTOP,
            LEFTTOP,
            RIGHTBOTTOM,
            LEFTBOTTOM,
        };

        int PlaceInsertOnTopBottom(FamilySymbol symbol, EditInsertViewModel vm, XYZ pos, PlanarFace face, COLUMN_FACE faceType, XYZ refDir)
        {
            FamilyInstance instance = _doc.Create.NewFamilyInstance(
                face,
                pos,
                refDir,
                symbol);

            // フェーズ
            instance.CreatedPhaseId = _phaseId;


            // ホスト面設定
            instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE).Set(PCCOLUMNPLAN_COLUMN_FACENAME[(int)faceType]);

            return instance.Id.IntegerValue;
        }

        XYZ GetTopBottomPosition(XYZ center, EditInsertTopBottomInputViewModel vm, TOPBOTTOMPOSITION_TYPE type)
        {
            switch (type)
            {
                case TOPBOTTOMPOSITION_TYPE.RIGHTTOP:
                    return new XYZ(center.X + vm.HoriPosInnerUnit, center.Y + vm.VerPosInnerUnit, center.Z);
                case TOPBOTTOMPOSITION_TYPE.LEFTTOP:
                    return new XYZ(center.X - vm.HoriPosInnerUnit, center.Y + vm.VerPosInnerUnit, center.Z);
                case TOPBOTTOMPOSITION_TYPE.RIGHTBOTTOM:
                    return new XYZ(center.X + vm.HoriPosInnerUnit, center.Y - vm.VerPosInnerUnit, center.Z);
                case TOPBOTTOMPOSITION_TYPE.LEFTBOTTOM:
                    return new XYZ(center.X - vm.HoriPosInnerUnit, center.Y - vm.VerPosInnerUnit, center.Z);
            }

            return null;
        }

        /// <summary>
        /// 側面にインサート配置
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="insertData"></param>
        /// <param name="sidePlaceType"></param>
        /// <param name="inputData"></param>
        /// <returns></returns>
        bool PlaceInsertOnSide(
            FamilySymbol symbol,
            EditInsertViewModel vm,
            out EditInsertViewModel placedInsertData)
        {
            placedInsertData = new EditInsertViewModel();

            try
            {
                int verTypeMulti = vm.SideInput.VerType == (int)INSERT_SIDE_VERTICAL_TYPE.FROMLOWER || vm.SideInput.VerType == (int)INSERT_SIDE_VERTICAL_TYPE.FROMCOLBOTTOM ? 1 : -1;

                if (!symbol.IsActive)
                    symbol.Activate();

                List<int> elementIdList = new List<int>();
                if (vm.Side1)
                {
                    // 1面
                    elementIdList.AddRange(PlaceInsertOnSide(symbol, vm, COLUMN_FACE.SIDE1, verTypeMulti));
                }

                if (vm.Side2)
                {
                    // 2面
                    elementIdList.AddRange(PlaceInsertOnSide(symbol, vm, COLUMN_FACE.SIDE2, verTypeMulti));
                }

                if (vm.Side3)
                {
                    // 3面
                    elementIdList.AddRange(PlaceInsertOnSide(symbol, vm, COLUMN_FACE.SIDE3, verTypeMulti));
                }

                if (vm.Side4)
                {
                    // 4面
                    elementIdList.AddRange(PlaceInsertOnSide(symbol, vm, COLUMN_FACE.SIDE4, verTypeMulti));
                }
                //　
                placedInsertData.DeepCopy(vm);
                placedInsertData.FamilyName = symbol.FamilyName;
                placedInsertData.TypeName = symbol.Name;
                placedInsertData.AttachedPartsNo = vm.AttachedPartsNo;
                placedInsertData.ElementIdList = elementIdList;

            }
            catch (Exception e)
            {
                Utilities.ShowExceptionMessage(e.Message);
                return false;
            }

            return true;
        }

        List<int> PlaceInsertOnSide(FamilySymbol symbol, EditInsertViewModel vm, COLUMN_FACE faceType, int verTypeMulti)
        {
            PlanarFace face = _columnFaces[(int)faceType];
            FamilyInstance instance;
            List<int> elementIdList = new List<int>();

            GetSideFaceInfo(face, vm, _baseElementLevel.Elevation, _topLevel.Elevation, faceType, out XYZ refDir, out XYZ offset);
            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.ONE)
            {
                instance = _doc.Create.NewFamilyInstance(face, offset, refDir, symbol);

                // フェーズ
                instance.CreatedPhaseId = _phaseId;

                // ホスト面
                instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE).Set(PCCOLUMNPLAN_COLUMN_FACENAME[(int)faceType]);
                elementIdList.Add(instance.Id.IntegerValue);
            }
            else
            {
                XYZ pos = null;
                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                {
                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                    {
                        switch (faceType)
                        {
                            case COLUMN_FACE.SIDE1:
                                pos = new XYZ(
                                        offset.X + i * vm.SideInput.HoriIntervalInnerUnit,
                                        offset.Y,
                                        offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit);
                                break;
                            case COLUMN_FACE.SIDE2:
                                pos = new XYZ(
                                            offset.X,
                                            offset.Y + i * vm.SideInput.HoriIntervalInnerUnit,
                                            offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit);
                                break;
                            case COLUMN_FACE.SIDE3:
                                pos = new XYZ(
                                            offset.X - i * vm.SideInput.HoriIntervalInnerUnit,
                                            offset.Y,
                                            offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit);
                                break;
                            case COLUMN_FACE.SIDE4:
                                pos = new XYZ(
                                            offset.X,
                                            offset.Y - i * vm.SideInput.HoriIntervalInnerUnit,
                                            offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit);
                                break;
                        }

                        instance = _doc.Create.NewFamilyInstance(
                            face,
                            pos,
                            refDir,
                            symbol);

                        // フェーズ
                        instance.CreatedPhaseId = _phaseId;

                        // ホスト面設定
                        instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE).Set(PCCOLUMNPLAN_COLUMN_FACENAME[(int)faceType]);

                        elementIdList.Add(instance.Id.IntegerValue);
                    }
                }
            }
            return elementIdList;
        }

        /// <summary>
        /// 構造柱の各面情報の取得
        /// </summary>
        /// <param name="sideFace">面</param>
        /// <param name="vm">インサート情報</param>
        /// <param name="baseLevel">基準レベル</param>
        /// <param name="topLevel">上位レベル</param>
        /// <param name="sideFaceType"></param>
        /// <param name="refDir">参照方向</param>
        /// <param name="offset">オフセット</param>
        void GetSideFaceInfo(PlanarFace sideFace, EditInsertViewModel vm, double baseLevel, double topLevel, COLUMN_FACE sideFaceType, out XYZ refDir, out XYZ offset)
        {
            BoundingBoxUV box = sideFace.GetBoundingBox();
            UV centerUV = (box.Max + box.Min) / 2;
            XYZ min = sideFace.Evaluate(box.Min);
            XYZ max = sideFace.Evaluate(box.Max);
            XYZ center = sideFace.Evaluate(centerUV);
            XYZ normal = sideFace.ComputeNormal(centerUV);
            XYZ tmp = normal.CrossProduct(XYZ.BasisZ);
            refDir = new XYZ(-tmp.X, -tmp.Y, tmp.Z);
            offset = GetSideFaceOffset(vm, baseLevel, topLevel, sideFaceType, min, max, center);
        }

        /// <summary>
        /// 面オフセットの取得
        /// </summary>
        /// <param name="vm">インサート情報</param>
        /// <param name="baseLevel">基準レベル</param>
        /// <param name="topLevel">上位レベル</param>
        /// <param name="sideFaceType">構造柱の面</param>
        /// <param name="min">最小点</param>
        /// <param name="max">最大点</param>
        /// <param name="center">中心点</param>
        /// <returns>面オフセット</returns>
        XYZ GetSideFaceOffset(EditInsertViewModel vm, double baseLevel, double topLevel, COLUMN_FACE sideFaceType, XYZ min, XYZ max, XYZ center)
        {
            double x = 0, y = 0, z = 0;

            switch (sideFaceType)
            {
                case COLUMN_FACE.SIDE1:
                    // X座標の算出
                    if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        x = min.X + vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        x = max.X - vm.SideInput.HoriPosInnerUnit;
                    else
                        x = center.X + vm.SideInput.HoriPosInnerUnit;
                    // Y座標の算出
                    y = center.Y;
                    break;

                case COLUMN_FACE.SIDE2:
                    // X座標の算出
                    x = center.X;
                    // Y座標の算出
                    if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        y = min.Y + vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        y = max.Y - vm.SideInput.HoriPosInnerUnit;
                    else
                        y = center.Y + vm.SideInput.HoriPosInnerUnit;
                    break;

                case COLUMN_FACE.SIDE3:
                    // X座標の算出
                    if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        x = min.X - vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        x = max.X + vm.SideInput.HoriPosInnerUnit;
                    else
                        x = center.X - vm.SideInput.HoriPosInnerUnit;
                    // Y座標の算出
                    y = center.Y;
                    break;

                case COLUMN_FACE.SIDE4:
                    // X座標の算出
                    x = center.X;
                    // Y座標の算出
                    if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT)
                        y = min.Y - vm.SideInput.HoriPosInnerUnit;
                    else if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                        y = max.Y + vm.SideInput.HoriPosInnerUnit;
                    else
                        y = center.Y - vm.SideInput.HoriPosInnerUnit;
                    break;

                default:
                    break;
            }

            // Zは共通
            switch (vm.SideInput.VerType)
            {
                case (int)INSERT_SIDE_VERTICAL_TYPE.FROMLOWER:
                    z = baseLevel + vm.SideInput.VerPosInnerUnit;
                    break;

                case (int)INSERT_SIDE_VERTICAL_TYPE.FROMUPPER:
                    z = topLevel - vm.SideInput.VerPosInnerUnit;
                    break;

                case (int)INSERT_SIDE_VERTICAL_TYPE.FROMCOLBOTTOM:
                    z = Math.Min(min.Z, max.Z) + vm.SideInput.VerPosInnerUnit;
                    break;

                case (int)INSERT_SIDE_VERTICAL_TYPE.FROMCOLTOP:
                    z = Math.Max(min.Z, max.Z) - vm.SideInput.VerPosInnerUnit;
                    break;

                default:
                    break;
            }

            return new XYZ(x, y, z);
        }

        /// <summary>
        /// 避雷導体用電線配置
        /// </summary>
        /// <param name="conductorData"></param>
        /// <returns></returns>
        bool PlaceConductor(PcColumnPlanColumnModel columnLeader,
            EditConductorViewModel conductorData, CASTDIRECTION_TYPE castDirection, out EditConductorViewModel convertConductorData)
        {
            convertConductorData = null;
            // 配置する情報がない
            if (conductorData == null)
                return true;

            // 角度変換
            conductorData.ConvertForPcColumnPlan(castDirection);

            FamilySymbol symbol = Utilities.GetLoadedFamilySymbol(_doc, BuiltInCategory.OST_ElectricalEquipment, conductorData.FamilyName, conductorData.TypeName);

            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_CONDUCTOR))
            {
                try
                {
                    t.Start();

                    if (!symbol.IsActive)
                        symbol.Activate();

                    // どの面に配置か決定
                    COLUMN_FACE faceType = GetSideFaceToPlaceConductor(conductorData, out XYZ pos, out double distance);
                    FamilyInstance instance = _doc.Create.NewFamilyInstance(pos, symbol, _baseElementLevel, StructuralType.NonStructural);

                    Line line = Line.CreateBound(pos, new XYZ(pos.X, pos.Y, pos.Z + 10));

                    switch (faceType)
                    {
                        case COLUMN_FACE.SIDE1:
                            instance.Location.Rotate(line, -Math.PI / 2);
                            break;
                        case COLUMN_FACE.SIDE2:
                            // 回転無し
                            break;
                        case COLUMN_FACE.SIDE3:
                            instance.Location.Rotate(line, Math.PI / 2);
                            break;

                        case COLUMN_FACE.SIDE4:
                            instance.Location.Rotate(line, Math.PI);
                            break;
                    }

                    // 避雷導体用電線の長さを取得
                    double conductorLength = GetPlaceConductorLenght(faceType, conductorData);
                    instance.LookupParameter(Const.CONDUCTOR_PARAM_LENGTH).Set(conductorLength);
                    conductorData.ConductorLength = conductorLength;

                    // PC高さ
                    instance.LookupParameter(Const.CONDUCTOR_PARAM_PCHEIGHT).Set(_concreteHeight);

                    // 上下突き出し長さ
                    instance.LookupParameter(Const.CONDUCTOR_PARAM_TOPLENGTH).Set(conductorData.TopLengthInnerUnit);
                    instance.LookupParameter(Const.CONDUCTOR_PARAM_BOTTOMLENGTH).Set(conductorData.BottomLengthInnerUnit);

                    // 柱面からの距離(ボイド位置の調整)
                    instance.LookupParameter(Const.CONDUCTOR_PARAM_DISTANCETOCOLUMNFACE).Set(distance);

                    // オフセットを下端決定した要素の高さに更新
                    //instance.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(_baseElementLevel.Elevation);
                    // オフセットを、柱下端-クリアランスの高さに更新
                    double offset = columnLeader.BaseLevelOffset - columnLeader.MarkSetting.SlabClearanceInternalUnits;
                    instance.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM).Set(offset);

                    // 床クリアランス 追加されていない可能性があるのでtry
                    try
                    {
                        instance.LookupParameter(Const.CONDUCTOR_PARAM_CLEARANCE).Set(columnLeader.MarkSetting.SlabClearanceInternalUnits);
                    }
                    catch (Exception)
                    { }

                    // フェーズ
                    instance.CreatedPhaseId = _phaseId;

                    // ホスト面設定
                    instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE).Set(PCCOLUMNPLAN_COLUMN_FACENAME[(int)faceType]);

                    t.Commit();

                    // 配置済み情報作成
                    convertConductorData = new EditConductorViewModel();
                    convertConductorData.DeepCopy(conductorData);
                    convertConductorData.FamilyName = conductorData.FamilyName;
                    convertConductorData.TypeName = conductorData.TypeName;
                    convertConductorData.AttachedPartsNo = conductorData.AttachedPartsNo;
                    convertConductorData.ElementIdList = new List<int>() { instance.Id.IntegerValue };
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message);
                    return false;
                }
            }
            return true;
        }


        /// <summary>
        /// ポイントが一番近い面取得
        /// </summary>
        /// <param name="columnData"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        COLUMN_FACE GetSideFaceToPlaceConductor(EditConductorViewModel vm, out XYZ pos, out double min)
        {
            XYZ columnPos = (_column.Location as LocationPoint).Point;
            pos = new XYZ(columnPos.X + vm.HoriPosInnerUnit, columnPos.Y + vm.VerPosInnerUnit, 0);

            COLUMN_FACE sideFaecType = COLUMN_FACE.SIDE1;
            min = 0;

            for (int i = (int)COLUMN_FACE.SIDE1; i <= (int)COLUMN_FACE.SIDE4; i++)
            {
                double distance = GeomUtilities.GetDistance(_columnFaces[i], pos);

                if (min == 0 || min > distance)
                {
                    min = distance;
                    sideFaecType = (COLUMN_FACE)i;
                }
            }

            return sideFaecType;
        }

        /// <summary>
        /// 避雷導体用電線の長さを取得
        /// </summary>
        /// <param name="faceType"></param>
        /// <param name="conductorData"></param>
        /// <returns></returns>
		double GetPlaceConductorLenght(COLUMN_FACE faceType, EditConductorViewModel conductorData)
        {
            PcColumnPlanDimensions dimensions = new PcColumnPlanDimensions(_doc);

            double length = UnitUtils.ConvertToInternalUnits(CONDUCTOR_LENGTH_DEFAULT, UnitTypeId.Millimeters);
            double offset = UnitUtils.ConvertToInternalUnits(CONDUCTOR_OFFSET_DEFAULT, UnitTypeId.Millimeters);
            double abs_X = Math.Abs(conductorData.HoriPosInnerUnit) + length;
            double abs_Y = Math.Abs(conductorData.VerPosInnerUnit) + length;
            double distance = UnitUtils.ConvertToInternalUnits(CONDUCTOR_DISTANCE_DEFAULT, UnitTypeId.Millimeters);
            double diff = 0;

            switch (faceType)
            {
                // 編集画面：1面　部材図：A面
                case COLUMN_FACE.SIDE1:
                    distance = Math.Min(dimensions.BOTTOM_INSERTDIMENSION_7_A_POS, dimensions.TOP_INSERTDIMENSION_5_A_POS);
                    diff = abs_Y - Math.Abs(distance) - offset;
                    break;

                // 編集画面：3面　部材図：D面
                case COLUMN_FACE.SIDE3:
                    diff = abs_Y - distance;
                    break;

                // 編集画面：2面　部材図：C面
                // 編集画面：4面　部材図：B面
                case COLUMN_FACE.SIDE2:
                case COLUMN_FACE.SIDE4:
                    diff = abs_X - distance;
                    break;
            }

            if (diff >= 0)
            {
                length = length - diff - offset;
            }
            else
            {
                length = length - offset;
            }

            return length;
        }
    }

}
