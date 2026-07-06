#define OVERWRITE_ALL

#region Namespaces
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using FsrpcDiagram.ColumnKeyPlan.Updater;
using FsrpcDiagram.ConvertModel.Updater;
using FsrpcDiagram.DegitalCheck;
using FsrpcDiagram.EstimationMemo;
using FsrpcDiagram.ExtensibleStorage;
using FsrpcDiagram.Models;
using FsrpcDiagram.UI;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Utils;
#endregion

namespace FsrpcDiagram
{
    class App : IExternalApplication
    {
        internal static App thisApp = null;

        ManagePcColumnPlanPane _pcColumnPlanPane;
        public void EnableManagePcColumnPlanPane(bool enable)
        {
            _pcColumnPlanPane.IsEnabled = enable;
        }
        public void UpdateManagePcColumnPlanPane(Document doc)
        {
            _pcColumnPlanPane.SetCurrentDocument(doc, true);
        }

        public void SetManagePcColumnPlanPane(Document doc)
        {
            _pcColumnPlanPane.SetCurrentDocument(doc);
        }

        public void SetManagePcColumnPlanPaneParentDoc(string parentPath)
        {
            _pcColumnPlanPane.SetParentDocumentIfOpened(parentPath);
        }

        // 柱脚高さ確認パネル
        public JointCheckPane _jointCheckPanel;
        public Dictionary<string, List<LevelJointModel>> _levelDataList = new Dictionary<string, List<LevelJointModel>>();

        public void EnableJoinCheckPanel(bool enable)
        {
            _jointCheckPanel.IsEnabled = enable;
        }
        public void SetJointCheckPanel(Document doc)
        {
            _jointCheckPanel.SetCurrentDocument(doc);
        }

        public void SetJoinCheckPanelParentDoc(string parentPath)
        {
            _jointCheckPanel.SetParentDocumentIfOpened(parentPath);
        }

        #region 拡張ストレージ
        /// <summary>
        /// （プライベート）プロジェクト設定情報の拡張ストレージ
        /// </summary>
        FsrpcConstructionData _fsrpcConstructionData;
        /// <summary>
        /// （パブリック）プロジェクト設定情報の拡張ストレージ
        /// </summary>
        public FsrpcConstructionData FsrpcConstructionData { get { return _fsrpcConstructionData; } }
        /// <summary>
        /// （プライベート）モデル変換情報の拡張ストレージ
        /// </summary>
        FsrpcColumnData _fsrpcColumnData;
        /// <summary>
        /// （パブリック）モデル変換情報の拡張ストレージ
        /// </summary>
        public FsrpcColumnData FsrpcColumnData { get { return _fsrpcColumnData; } }
        /// <summary>
        /// （プライベート）構造モデルと部材図の関係情報の拡張ストレージ
        /// </summary>
        FsrpcRelDiagram _fsrpcRelDiagram;
        /// <summary>
        /// （パブリック）構造モデルと部材図の関係情報の拡張ストレージ
        /// </summary>
        public FsrpcRelDiagram FsrpcRelDiagram { get { return _fsrpcRelDiagram; } }
        /// <summary>
        /// （プライベート）処理フラグの拡張ストレージ
        /// </summary>
        FsrpcOperationFlag _fsrpcOperationFlag;
        /// <summary>
        /// （パブリック）処理フラグの拡張ストレージ
        /// </summary>
        public FsrpcOperationFlag FsrpcOperationFlag { get { return _fsrpcOperationFlag; } }
        /// <summary>
        /// （プライベート）部材図変更履歴情報の拡張ストレージ
        /// </summary>
        FsrpcHistoryData _fsrpcHistoryData;
        /// <summary>
        /// （パブリック）部材図変更履歴情報の拡張ストレージ
        /// </summary>
        public FsrpcHistoryData FsrpcHistoryData { get { return _fsrpcHistoryData; } }
        /// <summary>
        /// （プライベート）リビジョン管理情報の拡張ストレージ
        /// </summary>
        FsrpcRevisionData _fsrpcRevisionData;
        /// <summary>
        /// （パブリック）リビジョン管理情報の拡張ストレージ
        /// </summary>
        public FsrpcRevisionData FsrpcRevisionData { get { return _fsrpcRevisionData; } }
        #endregion 拡張ストレージ

        #region アップデータ

        StructuralFoundationUpdater _structuralFoundationUpdater;

        #endregion アップデータ

        #region ツール処理中フラグ
        /// <summary>
        /// キープランビュー作成中フラグ
        /// </summary>
        public bool IsCreatingKeyPlanView = false;

        /// <summary>
        /// モデル変換中フラグ
        /// </summary>
        public bool IsConvertingModel = false;

        /// <summary>
        /// フカシ設定中フラグ
        /// </summary>
        public bool IsSettingFukashi = false;

        /// <summary>
        /// 主筋計画図作成中フラグ
        /// </summary>
        public bool IsCreatingRebarView = false;

        /// <summary>
        /// 部材図更新処理中フラグ
        /// </summary>
        public bool IsUpdatingPcColumnPlan = false;

        /// <summary>
        /// 先付部品編集画面表示中フラグ
        /// 柱をビューで選択中もON
        /// </summary>
        public bool IsShowingEditAttachedPartsDlg = false;

        /// <summary>
        /// インサート配置中フラグ
        /// </summary>
        public bool IsPlacingInsert = false;
        public bool PlaceInsertDuplicateDetected = false;

        #endregion ツール処理中フラグ

        #region マッピングテーブル
        public Dictionary<string, string> MappingTable = null;
        #endregion マッピングテーブル


        public Result OnStartup(UIControlledApplication a)
        {
            thisApp = this;

            // 必要なファイルのコピー
            CopyFiles();

            // リボン作成
            AddRibbon(a);

            // 柱脚高さ確認ドッキングパネル作成
            AddJointCheckPane(a);

            // ドッキングパネル作成
            AddManagePcColumnPlanPane(a);

            // スキーマ作成
            _fsrpcConstructionData = new FsrpcConstructionData(a.ActiveAddInId.GetGUID());
            _fsrpcColumnData = new FsrpcColumnData(a.ActiveAddInId.GetGUID());
            _fsrpcRelDiagram = new FsrpcRelDiagram(a.ActiveAddInId.GetGUID());
            _fsrpcOperationFlag = new FsrpcOperationFlag(a.ActiveAddInId.GetGUID());
            _fsrpcHistoryData = new FsrpcHistoryData(a.ActiveAddInId.GetGUID());
            _fsrpcRevisionData = new FsrpcRevisionData(a.ActiveAddInId.GetGUID());

            // イベント登録
            ControlledApplication ca = a.ControlledApplication;
            ca.DocumentOpened += new EventHandler<DocumentOpenedEventArgs>(OnDocumentOpened);

            ca.DocumentClosing += new EventHandler<DocumentClosingEventArgs>(OnDocumentClosing);

            a.ViewActivated += new EventHandler<ViewActivatedEventArgs>(OnViewActivated);

            a.DialogBoxShowing += new EventHandler<DialogBoxShowingEventArgs>(OnDialogBoxShowing);

            ca.DocumentSaved += new EventHandler<DocumentSavedEventArgs>(OnDocumentSaved);

            ca.FailuresProcessing += new EventHandler<FailuresProcessingEventArgs>(OnFailureProcessing);

            return Result.Succeeded;
        }

        string _pasteSimilarSymbolPasteId = "Dialog_Revit_PasteSimilarSymbolsPaste";
        Guid _columnOffsetFailure = new Guid("{0333405d-0662-4008-b9d6-8b638fc0db20}");             // 要素の結合は保持できません
        Guid _joinGeometryFailureId01 = new Guid("{fe859f1c-28f4-4550-830a-292c56f52baf}");
        Guid _joinGeometryFailureId02 = new Guid("{1b9dacf3-db22-45d5-b071-42516278ffb1}");
        Guid _failureDimensionReference = new Guid("{b44c8ba0-7a86-44c1-bbf1-2de8e2017266}");       // 1つまたは複数の寸法参照は無効です。あるいは、無効になりました。
        Guid _failureGroupEdit = new Guid("{5e68266d-05c6-4f54-aa65-5f0bac99b04e}");
        Guid _circularReferenceChain = new Guid("{b310b3d3-48eb-4d24-b01b-2044beb9ea4a}");          // ハイライト表示された要素には循環の参照チェーンがあります。
        //Guid _floorOverlap = new Guid("{8695a52f-2a88-4ca2-bedc-3676d5857af6}");
        //Guid _familyConfirm = new Guid("{859b1258-f764-49f0-b57a-0cc2c83aaa8e}");
        Guid _failureDetachColumn = new Guid("{6650b20b-592d-41a0-9f52-51f5f26e3fc3}");
        Guid _duplicateFailure = new Guid("{b4176cef-6086-45a8-a066-c3fd424c9412}");
        Guid _isConstraintSatisfied = new Guid("{74441dd6-e6dd-41ea-a57c-04f4a4957f19}");
        Guid _unlinkParameter = new Guid("{8b9a7a25-32da-45eb-a907-afcc8028798c}");

        /// <summary>
        /// Revitダイアログボックス表示前イベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnDialogBoxShowing(object sender, DialogBoxShowingEventArgs args)
        {
            string dialogid = args.DialogId;

            if (dialogid == _pasteSimilarSymbolPasteId && IsCreatingRebarView)
            {
                args.OverrideResult((int)MessageBoxResult.OK);
            }
        }

        /// <summary>
        /// ドキュメント保存時、部材図の場合、履歴番号位置の変更を保存
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnDocumentSaved(object sender, DocumentSavedEventArgs args)
        {
            Document doc = args.Document;
            if (!FsrpcRelDiagram.GetIsParent(doc))
            {
                PcColumnPlanHistoryDataViewModel list = FsrpcHistoryData.GetHistoryData(doc);
                bool isLocUpdated = false;
                if (list == null)
                    return;
                foreach (PcColumnPlanHistoryItemViewModel item in list.HistoryList)
                {
                    ElementId id = new ElementId(item.RevisionNoId);
                    Element element = doc.GetElement(id);
                    if (element == null)
                        continue;
                    XYZ loc = (element.Location as LocationPoint).Point;
                    if (!Utilities.IsNearlyEqual(loc, GeomUtilities.ConvertToXYZ(item.RevisionNoLoc)))
                    {
                        isLocUpdated = true;
                        item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                    }
                }
                if (isLocUpdated)
                {
                    list.LastUpdated = DateTimeUtilities.GetCurrentDateTime();
                    FsrpcHistoryData.SetHistoryData(doc, list);
                    /*if (_pcColumnPlanPane.VmData.ContainsKey(FsrpcRelDiagram.GetParentFileName(doc)))
                    {
                        ManagePcColumnPlanViewModel vm = _pcColumnPlanPane.VmData[FsrpcRelDiagram.GetParentFileName(doc)];
                        // TODO: 部材図の履歴情報の更新
                        foreach (PcColumnPlanViewModel plan in vm.PlanList)
                        {
                            if (plan.FilePath.Equals(doc.PathName, StringComparison.OrdinalIgnoreCase))
                                plan.History = list;
                        }
                    }*/
                }
            }
        }

        /// <summary>
        /// 警告メッセージイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnFailureProcessing(object sender, FailuresProcessingEventArgs args)
        {
            if (IsPlacingInsert)
            {
                PlacingInsertFailureProcess(args);
                return;
            }

            if (IsUpdatingPcColumnPlan)
            {
                UpdatingPcColumnPlanFailureProcess(args);
                return;
            }

            if (!IsConvertingModel && !IsSettingFukashi)
                return;

            FailuresAccessor fa = args.GetFailuresAccessor();
            IList<FailureMessageAccessor> failList = new List<FailureMessageAccessor>();
            failList = fa.GetFailureMessages(); // Inside event handler, get all warnings
            if (failList.Count > 0)
            {
                fa.DeleteAllWarnings();
#if DEBUG
                LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                    , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                    , LogUtility.DAYS_LIMIT);
#endif
                foreach (FailureMessageAccessor failure in failList)
                {
                    // check FailureDefinitionIds against ones that you want to dismiss, 
                    if (IsConvertingModel)
                    {
                        FailureDefinitionId failID = failure.GetFailureDefinitionId();
#if DEBUG
                        log.WriteLog(string.Format("警告「{0}(GUID={1}{2})」に対してデフォルト対策({3})を適用されます。"
                            , failure.GetDescriptionText()
                            , failID
                            , true == failure.GetFailingElementIds()?.Any() ? string.Format("、関連要素({0})", string.Join(" ," ,failure.GetFailingElementIds())) : string.Empty
                            , failure.GetDefaultResolutionCaption()));
#endif
                        if (failID.Guid == _joinGeometryFailureId01 ||
                            failID.Guid == _joinGeometryFailureId02 ||
                            failID.Guid == _failureDetachColumn ||
                            failID.Guid == _failureDimensionReference ||
                            //failID.Guid == _failureGroupEdit)
                            failID.Guid == _circularReferenceChain ||
                            failID.Guid == _columnOffsetFailure ||
                            failID.Guid == _isConstraintSatisfied ||
                            failID.Guid == _unlinkParameter )
                        {
                            failure.SetCurrentResolutionType(FailureResolutionType.Default);
                            fa.ResolveFailure(failure);
                        }
                        //else if(failID.Guid == _floorOverlap ||
                        //	failID.Guid == _familyConfirm)
                        //{
                        //	//fa.DeleteWarning(failure);
                        //}
                        else
                        {
                            string msg = failure.GetDescriptionText();
                            TaskDialog.Show("debug", msg);
                        }
                    }
                }

                args.SetProcessingResult(FailureProcessingResult.ProceedWithCommit);
            }
        }

        /// <summary>
        /// 先付部品配置の警告処理
        /// </summary>
        void PlacingInsertFailureProcess(FailuresProcessingEventArgs args)
        {
            FailuresAccessor fa = args.GetFailuresAccessor();
            IList<FailureMessageAccessor> failList = new List<FailureMessageAccessor>();
            failList = fa.GetFailureMessages(); // Inside event handler, get all warnings

            foreach (FailureMessageAccessor failure in failList)
            {
                if (failure.GetFailureDefinitionId().Guid == _duplicateFailure)
                {
#if DEBUG
                    LogUtility log = new LogUtility(FileManager.GetInstallFolderPath()
                        , string.Format(LogUtility.FILENAME_FORMAT, nameof(FsrpcDiagram), DateTime.Now.ToString(LogUtility.FILENAME_DATE_FORMAT))
                        , LogUtility.DAYS_LIMIT);
                    log?.WriteLog(string.Format("下記インサート({0})は重複配置が検知されました。", string.Join(", ", failure.GetFailingElementIds())));
#endif
                    fa.DeleteWarning(failure);
                    PlaceInsertDuplicateDetected = true;
                }
            }
        }

        /// <summary>
        /// 部材図更新時の警告処理
        /// </summary>
        /// <param name="args"></param>
        void UpdatingPcColumnPlanFailureProcess(FailuresProcessingEventArgs args)
        {
            FailuresAccessor fa = args.GetFailuresAccessor();
            IList<FailureMessageAccessor> failList = new List<FailureMessageAccessor>();
            failList = fa.GetFailureMessages(); // Inside event handler, get all warnings

            for (int i = failList.Count - 1; i >= 0; i--)
            {
                FailureMessageAccessor failure = failList.ElementAt(i);

                // ★★★対応すべき警告があったら適宜削除処理を入れる
            }
        }

        public Result OnShutdown(UIControlledApplication a)
        {
            // tempフォルダ削除
            DeleteTempFolders();

            return Result.Succeeded;
        }

        /// <summary>
        /// 必要なファイルをユーザ設定フォルダにコピー
        /// </summary>
        void CopyFiles()
        {
            // 設定ファイルフォルダが有るか
            string settingFolder = FileManager.GetSettingFolderPath();
            if (Directory.Exists(settingFolder) == false)
            {
                // フォルダ作成
                Directory.CreateDirectory(settingFolder);
            }

            // インストールフォルダ
            string srcFolder = FileManager.GetInstallFolderPath();

            foreach (string fileName in Const.FILES_TO_COPY)
            {
                string srcPath = Path.Combine(srcFolder, fileName);
                string destPath = Path.Combine(settingFolder, fileName);

                if (File.Exists(srcPath) == false)
                {
                    Utilities.ShowErrorMessage(string.Format(Properties.Resources.ERRMSG_SETTINGFILE_NOT_EXIST, srcPath));
                }
                else if (File.Exists(destPath) == false)
                {
                    File.Copy(srcPath, destPath);
                }
#if OVERWRITE_ALL
                else if (File.GetLastWriteTime(srcPath) > File.GetLastWriteTime(destPath))
                {
                    File.Copy(srcPath, destPath, true);
                }
#endif
            }

            // 更新日付を見て新しかったら上書きコピー
            foreach (string fileName in Const.FILES_TO_COPY_OVERWRITE)
            {
                string srcPath = Path.Combine(srcFolder, fileName);
                string destPath = Path.Combine(settingFolder, fileName);

                if (File.Exists(destPath) == false
                    || File.GetLastWriteTime(srcPath) > File.GetLastWriteTime(destPath))
                {
                    File.Copy(srcPath, destPath, true);
                }
            }
        }

        /// <summary>
        /// リボン作成
        /// </summary>
        /// <param name="a"></param>
        void AddRibbon(UIControlledApplication a)
        {
            // タブ生成
            try
            {
                a.CreateRibbonTab(Properties.Resources.LABEL_RIBBON_TABNAME);
            }
            catch (Exception)
            {
                //　タブ生成済み
            }

            // パネル生成
            RibbonPanel panel = a.CreateRibbonPanel(Properties.Resources.LABEL_RIBBON_TABNAME, Properties.Resources.LABEL_RIBBON_PANELNAME);

            // ボタン生成
            string path = Assembly.GetExecutingAssembly().Location;

            // 「事前準備」
            PushButtonData prepareCmd = new PushButtonData("prepare", Properties.Resources.LABEL_CMD_PREPAREINADVANCE, path, typeof(PrepareInAdvance.PrepareInAdvanceCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_PREPAREINADVANCE_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_PREPAREINADVANCE_S),
            };
            panel.AddItem(prepareCmd);

            // 「柱KEYプラン作成」
            PushButtonData columnKeyPlanCmd = new PushButtonData("columnKeyPlan", Properties.Resources.LABEL_CMD_COLUMNKEYPLAN, path, typeof(ColumnKeyPlan.ColumnKeyPlanCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_KEYPLAN_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_KEYPLAN_S),
            };
            panel.AddItem(columnKeyPlanCmd);

            // 「柱脚高さ確認」
            PushButtonData jointCheckCmd = new PushButtonData("jointCheck", Properties.Resources.LABEL_CMD_JOINTCHECK, path, typeof(JointCheck.JointCheckCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_JOINTCHECK_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_JOINTCHECK_S)
            };
            panel.AddItem(jointCheckCmd);

            // 「モデル変換」
            PushButtonData convertModelCmd = new PushButtonData("convertModel", Properties.Resources.LABEL_CMD_CONVERTMODEL, path, typeof(ConvertModel.ConvertModelCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_CONVERTMODEL_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_CONVERTMODEL_S),
            };
            panel.AddItem(convertModelCmd);

            // 「軸組図作成」
            PushButtonData framingElevationViewCmd = new PushButtonData("framingElevationView", Properties.Resources.LABEL_CMD_FRAMINGELEVATIONVIEW, path, typeof(FramingElevationView.FramingElevationViewCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_FRAMING_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_FRAMING_S),
            };
            panel.AddItem(framingElevationViewCmd);

            // 「プロジェクト設定」
            PushButtonData projectSettingCmd = new PushButtonData("projectSetting", Properties.Resources.LABEL_CMD_PROJECTSETTING, path, typeof(ProjectSetting.ProjectSettingCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_PROJECTSETTING_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_PROJECTSETTING_S),
            };
            panel.AddItem(projectSettingCmd);

            // 「柱主筋計画図作成」
            PushButtonData columnMainRebarPlanCmd = new PushButtonData("columnMainRebarPlan", Properties.Resources.LABEL_CMD_COLUMNMAINREBARPLAN, path, typeof(ColumnMainRebarPlan.ColumnMainRebarPlanCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_REBAR_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_REBAR_S),
            };
            panel.AddItem(columnMainRebarPlanCmd);

            // 「PC柱部材図管理」
            PushButtonData managePcColumnPlanCmd = new PushButtonData("managePcColumnPlan", Properties.Resources.LABEL_CMD_MANAGEPCCOLUMNPLAN, path, typeof(ManagePcColumnPlan.ManagePcColumnPlanCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_MANAGEPCPLAN_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_MANAGEPCPLAN_S),
            };
            panel.AddItem(managePcColumnPlanCmd);

            // 「部材情報出力」
            PushButtonData estimationMemoExportCmd = new PushButtonData("estimationMemoExportCmd", Properties.Resources.LABEL_CMD_ESTIMATIONMEMOEXPORT, path, typeof(EstimationMemoExportCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_ESTIMATIONMEMO_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_ESTIMATIONMEMO_S),
            };
            panel.AddItem(estimationMemoExportCmd);

            // 「設定」
            PushButtonData settingDlgCmd = new PushButtonData("settingDlgCmd", Properties.Resources.LABEL_CMD_SETTINGDLG, path, typeof(Setting.SettingDlgCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_SETTING_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_SETTING_S),
            };
            panel.AddItem(settingDlgCmd);

            // 「デジタルチェック」
            PushButtonData chekDigitalCmd = new PushButtonData("chekDigitalCmd", Properties.Resources.LABEL_CMD_DEGITALCHECK, path, typeof(DegitalCheckCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_DEGITALCHECK_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(chekDigitalCmd);

#if DEBUG
            panel.AddSeparator();

            // 「一括印刷」
            PushButtonData bulkPrintCmd = new PushButtonData("bulkPrintCmd", Properties.Resources.LABEL_CMD_BULKPRINT, path, typeof(Setting.SettingDlgCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_CMD_BULKPRINT_L),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_CMD_BULKPRINT_S),
            };
            panel.AddItem(bulkPrintCmd);

            PushButtonData testToGroup = new PushButtonData("testToGroup", "主筋グループテスト", path, typeof(Test.TestMainRebarGroupCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testToGroup);

            //PushButtonData testToSplit = new PushButtonData("testToSplit", "柱分割", path, typeof(Test.TestToSplitColumnCmd).FullName)
            //{
            //    LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
            //    Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            //};
            //panel.AddItem(testToSplit);

            //PushButtonData testToPlaceAttachedParts = new PushButtonData("testToPlaceAttachedParts", "先付部品配置", path, typeof(Test.TestToPlaceAtachedPartsCmd).FullName)
            //{
            //    LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
            //    Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            //};
            //panel.AddItem(testToPlaceAttachedParts);

            PushButtonData testExportParam = new PushButtonData("testExportParams", "属性出力テスト", path, typeof(Test.TestExportParamCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testExportParam);

            //PushButtonData testPlaceDetailCompo = new PushButtonData("testPlaceDetailCompo", "立面図ビュー作成→詳細項目配置", path, typeof(Test.TestPlaceDetailCompoCmd).FullName)
            //{
            //    LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
            //    Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            //};
            //panel.AddItem(testPlaceDetailCompo);

            PushButtonData testPrint = new PushButtonData("testPrint", "印刷", path, typeof(Test.TestToPrintSheets).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testPrint);

            //PushButtonData testFloor = new PushButtonData("floorConnect", "床接続確認", path, typeof(Test.TestToFindConnectedFloor).FullName)
            //{
            //    LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
            //    Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            //};
            //panel.AddItem(testFloor);

            PushButtonData testAttach = new PushButtonData("testAttach", "アタッチ確認", path, typeof(Test.TestGetAttachedElementsCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testAttach);

            PushButtonData testPcColumnPlan = new PushButtonData("testPcColumnPlan", "部材図テスト", path, typeof(Test.TestToCreatePcColumnPlanCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testPcColumnPlan);

            PushButtonData testDelBackupFiles = new PushButtonData("testDelBackupFiles", "バックアップ削除", path, typeof(Test.TestDeleteBackupFileCmd).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testDelBackupFiles);

            PushButtonData testExportCatJpName = new PushButtonData("testExportCatJpName", "カテゴリ名称出力", path, typeof(Test.TestExportCategoryJapaneseName).FullName)
            {
                LargeImage = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_L.ToBitmap()),
                Image = ImageSourceForBitmap(Properties.Resources.ICON_DEFAULT_S.ToBitmap()),
            };
            panel.AddItem(testExportCatJpName);
#endif
        }

        /// <summary>
        /// ドッキングパネル作成
        /// </summary>
        /// <param name="a"></param>
        void AddManagePcColumnPlanPane(UIControlledApplication a)
        {
            // 部材管理画面作成
            _pcColumnPlanPane = new ManagePcColumnPlanPane();
            DockablePaneId id = new DockablePaneId(new Guid(ManagePcColumnPlanPane.PANE_GUID));
            a.RegisterDockablePane(id, Properties.Resources.LABEL_MANAGEPCCOLUMN_PANE, _pcColumnPlanPane as IDockablePaneProvider);

            DockablePaneProviderData data = new DockablePaneProviderData();
            _pcColumnPlanPane.SetupDockablePane(data);
        }

        /// <summary>
        /// 柱脚高さ確認ドッキングパネル作成
        /// </summary>
        /// <param name="app"></param>
        void AddJointCheckPane(UIControlledApplication app)
        {
            // 柱脚高さ確認画面作成
            _jointCheckPanel = new JointCheckPane();
            DockablePaneId jointId = new DockablePaneId(new Guid(JointCheckPane.PANE_GUID));
            app.RegisterDockablePane(jointId, Properties.Resources.LABEL_JOINTCHECK_PANE, _jointCheckPanel as IDockablePaneProvider);

            DockablePaneProviderData jointData = new DockablePaneProviderData();
            _jointCheckPanel.SetupDockablePane(jointData);
        }

        /// <summary>
        /// ドッキングパネル表示
        /// </summary>
        /// <param name="uiapp"></param>
        public void ShowManagePcColumnPlanPane(UIApplication uiapp)
        {
            DockablePaneId id = new DockablePaneId(new Guid(ManagePcColumnPlanPane.PANE_GUID));
            DockablePane pane = uiapp.GetDockablePane(id);

            if (pane.IsShown())
                pane.Hide();

            pane.Show();
        }

        public void ShowJointCheckPane(UIApplication uiapp)
        {
            DockablePaneId id = new DockablePaneId(new Guid(JointCheckPane.PANE_GUID));
            DockablePane pane = uiapp.GetDockablePane(id);

            if (pane.IsShown())
                pane.Hide();

            pane.Show();
        }

        /// <summary>
        /// ドキュメントオープンイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnDocumentOpened(object sender, DocumentOpenedEventArgs args)
        {
            RegisterDetailComponentUpdater(args.Document.Application.ActiveAddInId);

            RegisterStructuralFoundationUpdater(args.Document.Application.ActiveAddInId);

        }

        /// <summary>
        /// ドキュメントクロージングイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnDocumentClosing(object sender, DocumentClosingEventArgs args)
        {
            _pcColumnPlanPane.RemoveData(args.Document.PathName);
            _jointCheckPanel.RemoveData(args.Document.PathName);
        }

        /// <summary>
        /// ビューアクティブイベント
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public void OnViewActivated(object sender, ViewActivatedEventArgs args)
        {
            if (args.Document.IsFamilyDocument)
            {
                EnableManagePcColumnPlanPane(false);
                EnableJoinCheckPanel(false);
            }
            else if (FsrpcRelDiagram.GetIsParent(args.Document))
            {
                if (IsShowingEditAttachedPartsDlg == false)
                    EnableManagePcColumnPlanPane(true);

                // 部材図管理画面更新
                SetManagePcColumnPlanPane(args.Document);

                // 柱脚高さ確認画面更新
                EnableJoinCheckPanel(true);
                SetJointCheckPanel(args.Document);
            }
            else
            {
                if (IsShowingEditAttachedPartsDlg == false)
                    EnableManagePcColumnPlanPane(true);

                string parentPath = FsrpcRelDiagram.GetParentFileName(args.Document);
                if (parentPath != string.Empty)
                {
                    SetManagePcColumnPlanPaneParentDoc(parentPath);

                    // 柱脚高さ確認画面更新
                    EnableJoinCheckPanel(true);
                    SetJoinCheckPanelParentDoc(parentPath);
                }

                //EnableManagePcColumnPlanPane(false);
            }
        }

        /// <summary>
        /// 詳細項目アップデータ登録
        /// </summary>
        /// <param name="id"></param>
        void RegisterDetailComponentUpdater(AddInId id)
        {
            DetailComponentUpdater updater = new DetailComponentUpdater(id);
            if (UpdaterRegistry.IsUpdaterRegistered(updater.GetUpdaterId()))
                return;

            // 登録
            UpdaterRegistry.RegisterUpdater(updater);

            UpdaterRegistry.AddTrigger(updater.GetUpdaterId(), new ElementCategoryFilter(BuiltInCategory.OST_DetailComponents), Element.GetChangeTypeAny());        // →パラメータに変更した

        }

        void RegisterStructuralFoundationUpdater(AddInId id)
        {
            if (_structuralFoundationUpdater == null)
                _structuralFoundationUpdater = new StructuralFoundationUpdater(id);

            if (UpdaterRegistry.IsUpdaterRegistered(_structuralFoundationUpdater.GetUpdaterId()))
                return;

            // 登録
            UpdaterRegistry.RegisterUpdater(_structuralFoundationUpdater);
            UpdaterRegistry.AddTrigger(_structuralFoundationUpdater.GetUpdaterId(), new ElementCategoryFilter(BuiltInCategory.OST_StructuralFoundation), Element.GetChangeTypeGeometry());

            // モデル変換中のみ、Enableにする
            UpdaterRegistry.DisableUpdater(_structuralFoundationUpdater.GetUpdaterId());
        }

        public void EnableStructuralFoundationUpdater(Document doc)
        {
            if (UpdaterRegistry.IsUpdaterEnabled(_structuralFoundationUpdater.GetUpdaterId()) == false)
                UpdaterRegistry.EnableUpdater(_structuralFoundationUpdater.GetUpdaterId());

            // 構造基礎のオフセット保存
            List<FamilyInstance> instanceList = Utilities.GetStructuralFoundationList(doc);
            Dictionary<ElementId, double> offsetMap = instanceList.ToDictionary(x => x.Id, x => x.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM).AsDouble());
            _structuralFoundationUpdater.SetOffsetMap(offsetMap);
        }

        public void DisableStructuralFoundationUpdater()
        {
            if (UpdaterRegistry.IsUpdaterEnabled(_structuralFoundationUpdater.GetUpdaterId()))
                UpdaterRegistry.DisableUpdater(_structuralFoundationUpdater.GetUpdaterId());
        }

        /// <summary>
        /// 他に起動しているRevitがなければ、進捗画面用のtempフォルダを全て削除
        /// </summary>
        bool DeleteTempFolders()
        {
            Process current = Process.GetCurrentProcess();

            Process[] revitProcessList = Process.GetProcessesByName("Revit");
            if (revitProcessList.Count() >= 2)
            {
                // 現在のプロセス以外にもRevitが起動している
                return false;
            }
            if (revitProcessList.Count() == 1
                && revitProcessList[0].Id != current.Id)
            {
                // 起動しているRevitが現在プロセスでない→来ないはず
                return false;
            }

            // tempフォルダ一括削除
            string[] tempFolderList = Directory.GetDirectories(FileManager.GetSettingFolderPath(), "temp*");
            foreach (string tempFolder in tempFolderList)
            {
                try
                {
                    Directory.Delete(tempFolder, true);
                }
                catch (Exception)
                {
                    continue;
                }
            }

            return true;
        }

        [DllImport("gdi32.dll", EntryPoint = "DeleteObject")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject([In] IntPtr hObject);

        public System.Windows.Media.ImageSource ImageSourceForBitmap(Bitmap bmp)
        {
            var handle = bmp.GetHbitmap();
            try
            {
                return Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
            finally { DeleteObject(handle); }
        }
    }
}
