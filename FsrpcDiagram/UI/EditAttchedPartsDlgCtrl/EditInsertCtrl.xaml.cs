using Autodesk.Revit.DB;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using static FsrpcDiagram.UI.EditAttachedPartsDlg;
using static FsrpcDiagram.Utils.Const;
using WINDLG = Microsoft.WindowsAPICodePack.Dialogs;

namespace FsrpcDiagram.UI.EditAttchedPartsDlgCtrl
{
    /// <summary>
    /// EditInsertCtrl.xaml の相互作用ロジック
    /// </summary>
    public partial class EditInsertCtrl : UserControl
    {
        EditAttachedPartsDlg _parent;
        Document _doc;
        DLG_CTRL_TYPE _ctrlType;

        public EditInsertCtrl(EditAttachedPartsDlg parent, Document doc, DLG_CTRL_TYPE ctrlType)
        {
            InitializeComponent();

            _parent = parent;
            _doc = doc;
            _ctrlType = ctrlType;

            imageTopBottomOne.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_one.png", UriKind.Relative));
            imageTopBottomTwoHori.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_twohori.png", UriKind.Relative));
            imageTopbottomTwoVer.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_twover.png", UriKind.Relative));
            imageTopBottomFour.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_four.png", UriKind.Relative));
            imageTopBottomNone.Source = new BitmapImage(new Uri(@"..\Assets\insert_topbottom_none.png", UriKind.Relative));

            imageSideNone.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_none.png", UriKind.Relative));

            imageSideLowerLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_lowerleft.png", UriKind.Relative));
            imageSideLowerRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_lowerright.png", UriKind.Relative));
            imageSideLowerCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_lowercenter.png", UriKind.Relative));
            imageSideUpperLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_upperleft.png", UriKind.Relative));
            imageSideUpperRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_upperright.png", UriKind.Relative));
            imageSideUpperCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_uppercenter.png", UriKind.Relative));
            imageSideColBotLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_colbotleft.png", UriKind.Relative));
            imageSideColBotRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_colbotright.png", UriKind.Relative));
            imageSideColBotCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_colbotcenter.png", UriKind.Relative));
            imageSideColTopLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_coltopleft.png", UriKind.Relative));
            imageSideColTopRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_coltopright.png", UriKind.Relative));
            imageSideColTopCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_coltopcenter.png", UriKind.Relative));

            imageSideMultiLowerLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_lowerleft.png", UriKind.Relative));
            imageSideMultiLowerRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_lowerright.png", UriKind.Relative));
            imageSideMultiLowerCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_lowercenter.png", UriKind.Relative));
            imageSideMultiUpperLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_upperleft.png", UriKind.Relative));
            imageSideMultiUpperRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_upperright.png", UriKind.Relative));
            imageSideMultiUpperCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_uppercenter.png", UriKind.Relative));
            imageSideMultiColBotLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_colbotleft.png", UriKind.Relative));
            imageSideMultiColBotRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_colbotright.png", UriKind.Relative));
            imageSideMultiColBotCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_colbotcenter.png", UriKind.Relative));
            imageSideMultiColTopLeft.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_coltopleft.png", UriKind.Relative));
            imageSideMultiColTopRight.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_coltopright.png", UriKind.Relative));
            imageSideMultiColTopCenter.Source = new BitmapImage(new Uri(@"..\Assets\insert_side_multi_coltopcenter.png", UriKind.Relative));
        }

        /// <summary>
        /// インサート配置適用ボタン押下
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnApply_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            // 選択中柱取得
            List<EditAttachedPartsColumnViewModel> columnList = _parent.gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();
            if (columnList == null || columnList.Count == 0)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_COLUMN_NOTSELECTED, _parent.GetWindowHandler());
                return;
            }

            // 最小幅　最小奥行取得
            double minWidth = columnList.Min(x => x.Width);
            double minDepth = columnList.Min(x => x.Depth);

            double minHeight = columnList.Min(x => x.ConcreteLength);

            // 新規配置
            if (_ctrlType == DLG_CTRL_TYPE.NEW_INSERT)
            {
                // 配置対象のインサート取得
                EditAttachedPartViewModel insertData = _parent.gridNewInsert.SelectedItem as EditAttachedPartViewModel;
                if (insertData == null)
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_INSERT_NOTSELECTED, _parent.GetWindowHandler());
                    return;
                }

                EditInsertViewModel vm = this.DataContext as EditInsertViewModel;


                // 入力チェック
                if (HasError(vm, minWidth, minDepth, minHeight))
                {
                    return;
                }

                // 同じ配置条件で同じインサートが配置済みでないか
                if (HasSameInsertPlacement(columnList, vm, insertData.FamilyName, insertData.TypeName, out List<EditAttachedPartsColumnViewModel> hasList))
                {
                    // それ以外に配置するか確認
                    if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_INSERT_HASSAMEPLACEMENT, _parent.GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
                        return;
                }
                // 同じ情報以外の柱にのみ配置
                hasList.ForEach(x => columnList.Remove(x));

                // インサート配置
                if (PlaceInsert(columnList, insertData, vm))
                {
                    // 編集画面更新
                    _parent.UpdateEditAttachedParts();
                    Utilities.ShowInfoMessage(Properties.Resources.MSG_PLACE_INSERT_FINISH, _parent.GetWindowHandler());
                }
            }
            // 編集
            else
            {
                // 削除対象のインサート情報取得
                EditInsertViewModel delInsertData = _parent.gridEditInsert.SelectedItem as EditInsertViewModel;
                if (delInsertData == null)
                    return;


                // 編集確認メッセージ
                if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_EDIT_INSERT, _parent.GetWindowHandler()) == WINDLG.TaskDialogResult.Ok)
                {
                    EditInsertViewModel vm = this.DataContext as EditInsertViewModel;
                    // 入力チェック
                    if (HasError(vm, minWidth, minDepth, minHeight))
                    {
                        return;
                    }

                    // 同じ配置条件で同じインサートが配置済みでないか
                    if (HasSameInsertPlacement(columnList, vm, delInsertData.FamilyName, delInsertData.TypeName, out List<EditAttachedPartsColumnViewModel> hasList))
                    {
                        // それ以外に配置するか確認
                        if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_INSERT_HASSAMEPLACEMENT, _parent.GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
                            return;
                    }

                    // 同じ情報以外の柱にのみ編集
                    hasList.ForEach(x => columnList.Remove(x));


                    // 編集開始
                    if (EditPlacedInsert(columnList, delInsertData, vm))
                    {
                        // 表示更新
                        _parent.UpdateEditInsertList(_parent.DataContext as EditAttachedPartsDlgViewModel);
                        _parent.UpdateEditInsertData();
                        Utilities.ShowInfoMessage(Properties.Resources.MSG_EDIT_INSERT_FINISH, _parent.GetWindowHandler());
                    }
                }
            }
        }

        /// <summary>
        /// 同じ配置条件のインサートが配置済みでないか
        /// </summary>
        /// <param name="columnList">選択柱</param>
        /// <param name="vm">配置条件</param>
        /// <returns></returns>
        bool HasSameInsertPlacement(
            List<EditAttachedPartsColumnViewModel> columnList,
            EditInsertViewModel vm,
            string familyName,
            string typeName,
            out List<EditAttachedPartsColumnViewModel> hasList)
        {
            hasList = new List<EditAttachedPartsColumnViewModel>();

            foreach (EditAttachedPartsColumnViewModel columnData in columnList)
            {
                List<EditInsertViewModel> insertSameList = columnData.PlacedInsertDataList.FindAll(
                    x => x.IsSame(vm, true) &&
                    x.FamilyName == familyName &&
                    x.TypeName == typeName);
                if (insertSameList.Count != 0)
                    hasList.Add(columnData);

            }

            return hasList.Count > 0;
        }

        /// <summary>
        /// インサート編集
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        bool EditPlacedInsert(List<EditAttachedPartsColumnViewModel> columnList, EditInsertViewModel delInsertData, EditInsertViewModel vm)
        {
            EditAttachedPartViewModel insertData = new EditAttachedPartViewModel(_doc, delInsertData.FamilyName, delInsertData.TypeName, ATTACHEDPARTS_TYPE.INSERT);

            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_EDIT_ISNERT))
            {
                tg.Start();

                try
                {
                    // 配置済みのものを削除
                    if (!DeleteInsert(columnList, delInsertData))
                    {
                        tg.RollBack();
                        return false;
                    }

                    // 新規配置
                    if (!PlaceInsert(columnList, insertData, vm))
                    {
                        tg.RollBack();
                        return false;
                    }

                    if (!UpdatePlacedInsertInfo(columnList))
                    {
                        tg.RollBack();
                        return false;
                    }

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

        #region インサート配置
        bool PlaceInsert(List<EditAttachedPartsColumnViewModel> columnList, EditAttachedPartViewModel insertData, EditInsertViewModel vm)
        {
            App.thisApp.IsPlacingInsert = true;
            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_PLACE_INSERT))
            {
                try
                {
                    tg.Start();

                    bool bRet = true;
                    switch (vm.FaceType)
                    {
                        case (int)ATTACHEDPARTS_FACE_TYPE.TOP:
                        case (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM:
                            bRet = PlaceInsertOnTopBottom(columnList, insertData, vm);
                            break;
                        case (int)ATTACHEDPARTS_FACE_TYPE.SIDE:
                            bRet = PlaceInsertOnSide(columnList, insertData, vm);
                            break;
                    }

                    if (!bRet)
                    {
                        App.thisApp.IsPlacingInsert = false;
                        tg.RollBack();
                        return false;
                    }

                    if (!UpdatePlacedInsertInfo(columnList))
                    {
                        App.thisApp.IsPlacingInsert = false;
                        tg.RollBack();
                        return false;
                    }

                    // 処理フラグ更新
                    _parent.OpFlag.EditAttach = true;
                    App.thisApp.FsrpcOperationFlag.SetOperationFlag(_doc, _parent.OpFlag);

                    tg.Assimilate();
                }
                catch (Exception e)
                {
                    App.thisApp.IsPlacingInsert = false;
                    tg.RollBack();
                    Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
                    return false;
                }
            }
            App.thisApp.IsPlacingInsert = false;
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
            List<EditAttachedPartsColumnViewModel> columnList,
            EditAttachedPartViewModel insertData,
            EditInsertViewModel vm)
        {
            bool bTop = vm.FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP;
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_INSERT))
            {
                try
                {
                    t.Start();

                    if (!insertData.Symbol.IsActive)
                        insertData.Symbol.Activate();

                    foreach (EditAttachedPartsColumnViewModel columnData in columnList)
                    {
                        PlanarFace face = columnData.Faces[bTop ? (int)COLUMN_FACE.TOP : (int)COLUMN_FACE.BOTTOM];
                        BoundingBoxUV box = face.GetBoundingBox();
                        UV centerUV = (box.Max + box.Min) / 2;
                        XYZ center = face.Evaluate(centerUV);

                        XYZ normal = face.ComputeNormal(centerUV);
                        XYZ refDir = normal.CrossProduct(XYZ.BasisZ);

                        List<int> elementIdList = new List<int>();

                        FamilyInstance instance = null;
                        switch (vm.TopBottomPlaceType)
                        {
                            case (int)INSERT_TOPBOTTOM_PLACE_TYPE.ONE:
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                                break;
                            case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI:
                                // 右
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);

                                // 左
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X - vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                                break;

                            case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER:
                                // 上
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                                // 下
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y - vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                                break;
                            case (int)INSERT_TOPBOTTOM_PLACE_TYPE.FOUR:
                                // 右上
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);

                                // 左上
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X - vm.TopBottomInput.HoriPosInnerUnit, center.Y + vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);

                                // 右下
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X + vm.TopBottomInput.HoriPosInnerUnit, center.Y - vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);

                                // 左下
                                instance = _doc.Create.NewFamilyInstance(
                                    face,
                                    new XYZ(center.X - vm.TopBottomInput.HoriPosInnerUnit, center.Y - vm.TopBottomInput.VerPosInnerUnit, center.Z),
                                    refDir,
                                    insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                                break;
                        }

                        // 配置済みインサート情報作成
                        EditInsertViewModel placedInsertData = new EditInsertViewModel();
                        placedInsertData.DeepCopy(vm);
                        placedInsertData.FamilyName = insertData.FamilyName;
                        placedInsertData.TypeName = insertData.TypeName;
                        placedInsertData.AttachedPartsNo = insertData.AttachedPartsNo;
                        placedInsertData.ElementIdList = elementIdList;
                        columnData.PlacedInsertDataList.Add(placedInsertData);

                    }
                    t.Commit();
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
                    return false;
                }
            }
            return true;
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
            List<EditAttachedPartsColumnViewModel> columnList,
            EditAttachedPartViewModel insertData,
            EditInsertViewModel vm)
        {
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_PLACE_INSERT))
            {
                try
                {
                    t.Start();

                    int verTypeMulti = vm.SideInput.VerType == (int)INSERT_SIDE_VERTICAL_TYPE.FROMLOWER || vm.SideInput.VerType == (int)INSERT_SIDE_VERTICAL_TYPE.FROMCOLBOTTOM ? 1 : -1;

                    if (!insertData.Symbol.IsActive)
                        insertData.Symbol.Activate();

                    foreach (EditAttachedPartsColumnViewModel columnData in columnList)
                    {
                        List<int> elementIdList = new List<int>();
                        FamilyInstance instance = null;
                        if (vm.Side1)
                        {
                            // 1面
                            PlanarFace face = columnData.Faces[(int)COLUMN_FACE.SIDE1];
                            GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, COLUMN_FACE.SIDE1, out XYZ refDir, out XYZ offset);
                            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.ONE)
                            {
                                instance = _doc.Create.NewFamilyInstance(face, offset, refDir, insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                            }
                            else
                            {
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X + i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Y,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
                        }

                        if (vm.Side2)
                        {
                            // 2面
                            PlanarFace face = columnData.Faces[(int)COLUMN_FACE.SIDE2];
                            GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, COLUMN_FACE.SIDE2, out XYZ refDir, out XYZ offset);
                            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.ONE)
                            {
                                instance = _doc.Create.NewFamilyInstance(face, offset, refDir, insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                            }
                            else
                            {
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X,
                                                offset.Y + i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
                        }

                        if (vm.Side3)
                        {
                            // 3面
                            PlanarFace face = columnData.Faces[(int)COLUMN_FACE.SIDE3];
                            GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, COLUMN_FACE.SIDE3, out XYZ refDir, out XYZ offset);
                            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.ONE)
                            {
                                instance = _doc.Create.NewFamilyInstance(face, offset, refDir, insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                            }
                            else
                            {
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X - i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Y,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
                        }

                        if (vm.Side4)
                        {
                            // 4面
                            PlanarFace face = columnData.Faces[(int)COLUMN_FACE.SIDE4];
                            GetSideFaceInfo(face, vm, columnData.BaseLevelElevationInnerUnit, columnData.TopLevelElevationInnerUnit, COLUMN_FACE.SIDE4, out XYZ refDir, out XYZ offset);
                            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.ONE)
                            {
                                instance = _doc.Create.NewFamilyInstance(face, offset, refDir, insertData.Symbol);
                                elementIdList.Add(instance.Id.IntegerValue);
                            }
                            else
                            {
                                for (int i = 0; i < vm.SideInput.HoriSize; i++)
                                {
                                    for (int j = 0; j < vm.SideInput.VerSize; j++)
                                    {
                                        instance = _doc.Create.NewFamilyInstance(
                                            face,
                                            new XYZ(
                                                offset.X,
                                                offset.Y - i * vm.SideInput.HoriIntervalInnerUnit,
                                                offset.Z + verTypeMulti * j * vm.SideInput.VerIntervalInnerUnit),
                                            refDir,
                                            insertData.Symbol);
                                        elementIdList.Add(instance.Id.IntegerValue);
                                    }
                                }
                            }
                        }
                        // 配置済みインサート情報作成
                        EditInsertViewModel placedInsertData = new EditInsertViewModel();
                        placedInsertData.DeepCopy(vm);
                        placedInsertData.FamilyName = insertData.FamilyName;
                        placedInsertData.TypeName = insertData.TypeName;
                        placedInsertData.AttachedPartsNo = insertData.AttachedPartsNo;
                        placedInsertData.ElementIdList = elementIdList;
                        columnData.PlacedInsertDataList.Add(placedInsertData);

                    }
                    t.Commit();


                    if (App.thisApp.PlaceInsertDuplicateDetected)
                    {
                        App.thisApp.PlaceInsertDuplicateDetected = false;
                        //t.RollBack();
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_PLACEINSERT_DUPLICATE, _parent.GetWindowHandler());
                        return false;
                    }
                }
                catch (Exception e)
                {
                    Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
                    return false;
                }
            }
            return true;
        }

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


        #endregion

        #region エラーチェック
        bool HasError(EditInsertViewModel vm, double minWidth, double minDepth, double minHeight)
        {
            if (vm.FaceType == (int)ATTACHEDPARTS_FACE_TYPE.TOP
                || vm.FaceType == (int)ATTACHEDPARTS_FACE_TYPE.BOTTOM)
            {
                // 上面か上面
                return HasErrorTopBottomInput(vm, minWidth, minDepth);
            }
            else
            {
                // 側面
                return HasErrorSideInput(vm, minWidth, minDepth, minHeight);
            }
        }

        bool HasErrorTopBottomInput(EditInsertViewModel vm, double minWidth, double minDepth)
        {
            // 上面か上面
            switch (vm.TopBottomPlaceType)
            {
                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.ONE:
                    // 1つ
                    // -minWidth/2～+minWidth/2 かつ　-minDepth/2～+minDepth/2
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomHoriPos, -minWidth / 2, minWidth / 2) ||
                        !EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomVerPos, -minDepth / 2, minDepth / 2))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                    break;

                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_HORI:
                    // 左右に2つ
                    // 0～+minWidth/2かつ-minDepth/2～+minDepth/2
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomHoriPos, 0, minWidth / 2) ||
                        !EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomVerPos, -minDepth / 2, minDepth / 2))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                    break;

                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.TWO_VER:
                    // 上下に2つ
                    // -minWidth/2～+minWith/2かつ0～+minDepth/2
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomHoriPos, -minWidth / 2, minWidth / 2) ||
                        !EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomVerPos, 0, minDepth / 2))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                    break;

                case (int)INSERT_TOPBOTTOM_PLACE_TYPE.FOUR:
                    // 4つ
                    // 0～+minWith/2かつ0～+minDepth/2
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomHoriPos, 0, minWidth / 2) ||
                        !EditAttachedPartsUtils.IsTextDoubleInRange(textTopBottomVerPos, 0, minDepth / 2))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                    break;
            }
            return false;
        }

        bool HasErrorSideInput(EditInsertViewModel vm, double minWidth, double minDepth, double minHeight)
        {
            if (!vm.Side1 && !vm.Side2 && !vm.Side3 && !vm.Side4)
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_INSERT_SIDE_NOTSELECTED, _parent.GetWindowHandler());
                return true;
            }
            bool bWidth = vm.Side1 || vm.Side3;
            bool bDepth = vm.Side2 || vm.Side4;
            double min = bWidth && bDepth ? Math.Min(minWidth, minDepth) : (bWidth ? minWidth : minDepth);

            // 左右の位置
            if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT ||
                vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
            {
                if (!EditAttachedPartsUtils.IsTextDoubleInRange(textSideHoriPos, 0, min))
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                    return true;
                }
            }
            else
            {
                if (!EditAttachedPartsUtils.IsTextDoubleInRange(textSideHoriPos, -min / 2, min / 2))
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                    return true;
                }
            }

            // 上下の位置は制限なし
            if (!EditAttachedPartsUtils.IsTextDouble(textSideVerPos, out double val))
            {
                Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                return true;
            }


            if (vm.SidePlaceType == (int)INSERT_SIDE_PLACE_TYPE.MULTI)
            {
                // 数
                if (!EditAttachedPartsUtils.IsTextIntBiggerThanZero(textSideHoriSize, out int horiSize) ||
                    !EditAttachedPartsUtils.IsTextIntBiggerThanZero(textSideVerSize, out int verSize))
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                    return true;
                }

                // 左右間隔
                if (vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMLEFT ||
                    vm.SideInput.HoriType == (int)INSERT_SIDE_HORIZONTAL_TYPE.FROMRIGHT)
                {
                    // 0～min/horiSize
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textSideHoriInterval, 0, min / horiSize))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                }
                else
                {
                    //-min/HoriSize～+min/horiSize
                    if (!EditAttachedPartsUtils.IsTextDoubleInRange(textSideHoriInterval, -min / horiSize, min / horiSize))
                    {
                        Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                        return true;
                    }
                }
                // 上下間隔
                if (!EditAttachedPartsUtils.IsTextDoubleInRange(textSideVerInterval, 0, minHeight / verSize))
                {
                    Utilities.ShowErrorMessage(Properties.Resources.ERRMSG_EDIT_ATTACHEDPARTS_INPUTERROR, _parent.GetWindowHandler());
                    return true;
                }

            }
            return false;
        }

        public ObservableCollection<ValidationError> ValidationErrors { get; private set; }
        private void UserControl_Error(object sender, ValidationErrorEventArgs e)
        {
            if (ValidationErrors == null)
                ValidationErrors = new ObservableCollection<ValidationError>();

            if (e.Action == ValidationErrorEventAction.Added)
            {
                ValidationErrors.Add(e.Error);
            }
            else
            {
                ValidationErrors.Remove(e.Error);
            }
        }

        #endregion


        #region 削除
        /// <summary>
        /// 選択中インサートの削除
        /// ボタン押下イベント
        /// </summary>
        /// <returns></returns>
        public bool DeleteInsert()
        {
            // 選択中柱取得
            List<EditAttachedPartsColumnViewModel> columnList = _parent.gridColumn.SelectedItems.Cast<EditAttachedPartsColumnViewModel>().ToList();

            // 削除対象のインサート情報取得
            EditInsertViewModel insertData = _parent.gridEditInsert.SelectedItem as EditInsertViewModel;
            if (insertData == null)
                return false;

            // 削除確認メッセージ
            if (Utilities.ShowConfirmMessage(Properties.Resources.MSG_CONFIRM_DELETE_INSERT, _parent.GetWindowHandler()) != WINDLG.TaskDialogResult.Ok)
                return false;

            using (TransactionGroup tg = new TransactionGroup(_doc, Properties.Resources.TRANS_DELETE_INSERT))
            {
                tg.Start();

                try
                {
                    if (!DeleteInsert(columnList, insertData))
                    {
                        tg.RollBack();
                        return false;
                    }

                    if (!UpdatePlacedInsertInfo(columnList))
                    {
                        tg.RollBack();
                        return false;
                    }

                    tg.Assimilate();
                }
                catch (Exception e)
                {
                    tg.RollBack();
                    Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
                    return false;
                }
            }
            // 表示更新
            _parent.UpdateEditInsertList(_parent.DataContext as EditAttachedPartsDlgViewModel);
            _parent.UpdateEditInsertData();
            Utilities.ShowInfoMessage(Properties.Resources.MSG_DELETE_INSERT_FINSH, _parent.GetWindowHandler());

            return true;
        }


        /// <summary>
        /// インサート削除
        /// </summary>
        /// <param name="columnList"></param>
        /// <param name="insertData"></param>
        /// <returns></returns>
        bool DeleteInsert(List<EditAttachedPartsColumnViewModel> columnList, EditInsertViewModel insertData)
        {
            using (Transaction t = new Transaction(_doc, Properties.Resources.TRANS_DELETE_INSERT))
            {
                try
                {
                    t.Start();
                    foreach (EditAttachedPartsColumnViewModel columnData in columnList)
                    {
                        EditInsertViewModel delItem = columnData.PlacedInsertDataList.Find(x => x.IsSame(insertData));
                        if (delItem == null)
                            continue;

                        List<ElementId> delIds = new List<ElementId>();
                        foreach (int id in delItem.ElementIdList)
                        {
                            ElementId elemId = new ElementId(id);
                            Element elem = _doc.GetElement(elemId);
                            if (elem != null && elem.IsValidObject)
                                delIds.Add(elemId);
                        }
                        //delItem.ElementIdList.ForEach(x => delIds.Add(new ElementId(x)));

                        _doc.Delete(delIds);

                        columnData.PlacedInsertDataList.Remove(delItem);
                    }

                    t.Commit();
                }
                catch (Exception e)
                {
                    t.RollBack();
                    Utilities.ShowExceptionMessage(e.Message, _parent.GetWindowHandler());
                    return false;
                }
            }

            return true;

        }
        #endregion

        /// <summary>
        /// 拡張ストレージ更新
        /// </summary>
        /// <param name="columnList"></param>
        /// <returns></returns>
        bool UpdatePlacedInsertInfo(List<EditAttachedPartsColumnViewModel> columnList)
        {
            foreach (EditAttachedPartsColumnViewModel columnData in columnList)
            {
                App.thisApp.FsrpcColumnData.SetInsertData(_doc, columnData.Column, columnData.PlacedInsertDataList);
            }
            return true;
        }

    }
}
