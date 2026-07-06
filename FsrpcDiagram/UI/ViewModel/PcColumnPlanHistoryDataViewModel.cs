using Autodesk.Revit.DB;
using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;
using System.Linq;

namespace FsrpcDiagram.UI.ViewModel
{
    public class HistoryPartData
    {
        public bool IsInsertAdded { get; set; }
        public List<string> AddedInsertNo { get; set; }
        public bool IsInsertDeleted { get; set; }
        public List<string> DeletedInsertNo { get; set; }
        public bool IsInsertUpdated { get; set; }
        public List<string> UpdatedInsertNo { get; set; }
        public bool IsConductorAdded { get; set; }
        public bool IsConductorDeleted { get; set; }
        public bool IsConductorUpdated { get; set; }
        public bool IsMemberIncreased { get; set; }
        public List<string> IncreasedMemberMark { get; set; }
        public bool IsMemberDecreased { get; set; }
        public List<string> DecreasedMemberMark { get; set; }
        public bool IsDivided { get; set; }
        public string DivideFrom { get; set; }
        public string DivideTo { get; set; }
        public bool IsCombined { get; set; }

        public List<string> CombinedFrom { get; set; }
        public string CombinedTo { get; set; }

        public bool HasHistory
        {
            get
            {
                return IsInsertAdded || IsInsertDeleted || IsInsertUpdated
                    || IsConductorAdded || IsConductorDeleted || IsConductorUpdated
                    || IsMemberIncreased || IsMemberDecreased || IsDivided || IsCombined;
            }
        }

        public HistoryPartData()
        {
            AddedInsertNo = new List<string>();
            DeletedInsertNo = new List<string>();
            UpdatedInsertNo = new List<string>();
            IncreasedMemberMark = new List<string>();
            DecreasedMemberMark = new List<string>();
            CombinedFrom = new List<string>();
        }

        public string HistoryContent
        {
            get
            {
                StringBuilder sb = new StringBuilder();
                if (IsMemberIncreased || IsMemberDecreased || IsDivided || IsCombined)
                {
                    if (IsCombined || IsDivided)
                    {
                        if (IsCombined)
                        {
                            GetAttachedPartsChanges(sb);
                            if (sb.Length > 0)
                                sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                            sb.Append(string.Format(Properties.Resources.STR_HISTORY_COMBINE, CombinedTo, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, CombinedFrom)));
                        }
                        if (IsDivided)
                        {
                            GetAttachedPartsChanges(sb);
                            if (sb.Length > 0)
                                sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                            sb.Append(string.Format(Properties.Resources.STR_HISTORY_DIVIDE, DivideFrom, DivideTo));
                        }
                    }
                    else if (IsMemberIncreased || IsMemberDecreased)
                    {
                        if (IsMemberIncreased)
                        {
                            GetAttachedPartsChanges(sb);
                            if (sb.Length > 0)
                                sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                            sb.Append(string.Format(Properties.Resources.STR_HISTORY_INCREASE_MEMBER, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, IncreasedMemberMark)));
                        }
                        if (IsMemberDecreased)
                        {
                            GetAttachedPartsChanges(sb);
                            if (sb.Length > 0)
                                sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                            sb.Append(string.Format(Properties.Resources.STR_HISTORY_DECREASE_MEMBER, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, DecreasedMemberMark)));
                        }
                    }
                }
                else
                {
                    GetAttachedPartsChanges(sb);
                }
                return sb.ToString();
            }
        }

        public void GetAttachedPartsChanges(StringBuilder sb)
        {
            if (IsInsertAdded)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(string.Format(Properties.Resources.STR_HISTORY_ADD_INSERT, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, AddedInsertNo)));
            }
            if (IsInsertDeleted)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(string.Format(Properties.Resources.STR_HISTORY_DEL_INSERT, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, DeletedInsertNo)));
            }
            if (IsInsertUpdated)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(string.Format(Properties.Resources.STR_HISTORY_UPDATE_INSERT, string.Join(Properties.Resources.STR_HISTORY_SEPARATOR, UpdatedInsertNo)));
            }
            if (IsConductorAdded)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(Properties.Resources.STR_HISTORY_ADD_CONDUCTOR);
            }
            if (IsConductorDeleted)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(Properties.Resources.STR_HISTORY_DEL_CONDUCTOR);
            }
            if (IsConductorUpdated)
            {
                if (sb.Length > 0)
                    sb.Append(string.Format(Properties.Resources.STR_HISTORY_SEPARATOR));
                sb.Append(Properties.Resources.STR_HISTORY_UPDATE_CONDUCTOR);
            }
        }
    }

    [DataContract]
    public class PcColumnPlanHistoryItemViewModel : BaseViewModel
    {
        /*double _currentVersion;
        public double CurrentVersion
        {
            get { return _currentVersion; }
            set
            {
                _currentVersion = value;
                OnPropertyChanged(nameof(CurrentVersion));
                OnPropertyChanged(nameof(IsEditable));
            }
        }*/

        public Dictionary<int, string> RevisionDic { get; set; }
        // 表示インデックス（1～8：部材図に表示される履歴、0：部材図に表示されない履歴）
        int _displayIndex;
        [DataMember(Name = nameof(DisplayIndex))]
        public int DisplayIndex
        {
            get { return _displayIndex; }
            set
            {
                _displayIndex = value;
                OnPropertyChanged(nameof(DisplayIndex));
            }
        }
        // 処理用インデックス
        public int Index { get; set; }

        int _historyIndex;
        /// <summary>
        /// 履歴インデックス（内部処理用）（1から連番）(-1の場合、履歴注釈と履歴番号がまだ生成されない)
        /// </summary>
        [DataMember(Name = nameof(HistoryIndex))]
        public int HistoryIndex
        {
            get { return _historyIndex; }
            set
            {
                _historyIndex = value;
                OnPropertyChanged(nameof(HistoryIndex));
            }
        }

        bool _isAutoHistoryItem;
        /// <summary>
        /// 自動生成履歴フラグ（true：ツールで生成された履歴内容、false：ユーザで生成された履歴内容）
        /// </summary>
        [DataMember(Name = nameof(IsAutoHistoryItem))]
        public bool IsAutoHistoryItem
        {
            get { return _isAutoHistoryItem; }
            set
            {
                _isAutoHistoryItem = value;
                OnPropertyChanged(nameof(IsAutoHistoryItem));
            }
        }

        /// <summary>
        /// リビジョン番号（処理用、エンドユーザーが見えない）
        /// </summary>
        int _revisionNo;
        [DataMember(Name = nameof(RevisionNo))]
        public int RevisionNo
        {
            get { return _revisionNo; }
            set
            {
                _revisionNo = value;
                OnPropertyChanged(nameof(RevisionNo));
            }
        }

        int _displayRevisionNo;
        /// <summary>
        /// リビジョン番号（表示用、エンドユーザーが見える）
        /// </summary>
        [DataMember(Name = nameof(DisplayRevisionNo))]
        public int DisplayRevisionNo
        {
            get { return _displayRevisionNo; }
            set
            {
                _displayRevisionNo = value;
                OnPropertyChanged(nameof(DisplayRevisionNo));
                OnPropertyChanged(nameof(DisplayContent));
            }
        }

        int _revisionNoId;
        /// <summary>
        /// リビジョン番号の一般注釈ファミリインスタンスのID
        /// </summary>
        [DataMember(Name = nameof(RevisionNoId))]
        public int RevisionNoId
        {
            get { return _revisionNoId; }
            set
            {
                _revisionNoId = value;
                OnPropertyChanged(nameof(RevisionNoId));
            }
        }

        double[] _revisionNoLoc;
        /// <summary>
        /// リビジョン番号の一般注釈ファミリインスタンスの位置
        /// </summary>
        [DataMember(Name = nameof(RevisionNoLoc))]
        public double[] RevisionNoLoc
        {
            get { return _revisionNoLoc; }
            set
            {
                _revisionNoLoc = value;
                OnPropertyChanged(nameof(RevisionNoLoc));
            }
        }

        string _revisionDate;
        /// <summary>
        /// リビジョンの印字日付
        /// </summary>
        [DataMember(Name = nameof(RevisionDate))]
        public string RevisionDate
        {
            get { return _revisionDate; }
            set
            {
                _revisionDate = value;
                OnPropertyChanged(nameof(RevisionDate));
                OnPropertyChanged(nameof(DisplayContent));
            }
        }

        int _historyItemId;
        /// <summary>
        /// 履歴内容を表示する文字ファミリインスタンスのID
        /// </summary>
        [DataMember(Name = nameof(HistoryItemId))]
        public int HistoryItemId
        {
            get { return _historyItemId; }
            set
            {
                _historyItemId = value;
                OnPropertyChanged(nameof(HistoryItemId));
            }
        }

        string _description;
        /// <summary>
        /// 履歴内容
        /// </summary>
        [DataMember(Name = nameof(Description))]
        public string Description
        {
            get { return _description; }
            set
            {
                _description = value;
                OnPropertyChanged(nameof(Description));
                OnPropertyChanged(nameof(DisplayContent));
            }
        }

        string _createdDate;
        [DataMember(Name = nameof(CreatedDate))]
        public string CreatedDate
        {
            get { return _createdDate; }
            set
            {
                _createdDate = value;
                OnPropertyChanged(nameof(CreatedDate));
            }
        }

        public bool IsVisible
        {
            get { return DisplayIndex > 0; }
        }

        public bool IsEditable
        {
            get { return !IsAutoHistoryItem && DisplayIndex > 0; }
        }

        public string DisplayContent
        {
            get { return string.Format(Properties.Resources.FORMAT_HISTORYDATA_CONTENT, DisplayRevisionNo, RevisionDate, Description); }
        }

        public PcColumnPlanHistoryItemViewModel()
        {
            IsAutoHistoryItem = false;
            DisplayIndex = -1;
            HistoryIndex = -1;
            HistoryItemId = ElementId.InvalidElementId.IntegerValue;
            RevisionNoId = ElementId.InvalidElementId.IntegerValue;
            RevisionNoLoc = null;
            Description = null;
            CreatedDate = DateTimeUtilities.GetCurrentDateTime();
        }
    }

    [DataContract]
    public class PcColumnPlanHistoryDataViewModel : BaseViewModel
    {
        public RevisionDataViewModel RevisionData { get; set; }

        double _currentRevisionNo;
        /// <summary>
        /// 現状リビジョン
        /// </summary>
        [DataMember(Name = nameof(CurrentRevisionNo))]
        public double CurrentRevisionNo
        {
            get { return _currentRevisionNo; }
            set
            {
                _currentRevisionNo = value;
                OnPropertyChanged(nameof(CurrentRevisionNo));
            }
        }

        List<PcColumnPlanHistoryItemViewModel> _historyList;
        /// <summary>
        /// 履歴一覧
        /// </summary>
        [DataMember(Name = nameof(HistoryList))]
        public List<PcColumnPlanHistoryItemViewModel> HistoryList
        {
            get { return _historyList; }
            set
            {
                _historyList = value;
                OnPropertyChanged(nameof(HistoryList));
            }
        }

        string _lastUpdated;
        /// <summary>
        /// 最終更新日付
        /// </summary>
        [DataMember(Name = nameof(LastUpdated))]
        public string LastUpdated
        {
            get { return _lastUpdated; }
            set
            {
                _lastUpdated = value;
                OnPropertyChanged(nameof(LastUpdated));
            }
        }

        public PcColumnPlanHistoryDataViewModel()
        {
            CurrentRevisionNo = 0;
            HistoryList = new List<PcColumnPlanHistoryItemViewModel>();
            LastUpdated = Utils.DateTimeUtilities.GetCurrentDateTime();
        }

        public static bool AddAutoHistory(Document pcDoc, string content, PcColumnPlanHistoryDataViewModel historyData, RevisionDataViewModel revData)
        {
            FamilySymbol historyNoSymbol = Utilities.GetLoadedFamilySymbol(pcDoc, BuiltInCategory.OST_GenericAnnotation,
                    Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME, Const.PCCOLUMNPLAN_HISTORYNO_FAMILYTYPENAME);
            if (!historyNoSymbol.IsActive)
                historyNoSymbol.Activate();
            for (int i = 0; i < historyData.HistoryList.Count; i++)
            {
                PcColumnPlanHistoryItemViewModel item = historyData.HistoryList[i];
                item.Index = item.DisplayIndex;
            }
            ViewSheet sheet = Utilities.GetViewByName(pcDoc, Const.PCCOLUMNPLAN_SHEETNAME, typeof(ViewSheet)) as ViewSheet;
            Element element = new FilteredElementCollector(pcDoc).OfClass(typeof(TextNoteType)).Where(x => x.Name == Const.PCCOLUMNPLAN_HISTORYCONTENT_FAMILYTYPENAME).ToList().First();
            PcColumnPlanHistoryItemViewModel newHistory = new PcColumnPlanHistoryItemViewModel()
            {
                Description = content,
                DisplayRevisionNo = revData.CurrentRevision,
                IsAutoHistoryItem = true,
                RevisionDate = RevisionDataViewModel.GetRevisionDate(revData),
                RevisionDic = RevisionDataViewModel.GetRevDic(revData),
                RevisionNo = revData.CurrentRevision,
            };
            int index = -1;
            // 追加位置の検索
            for (int i = 0; i < historyData.HistoryList.Count; i++)
            {
                PcColumnPlanHistoryItemViewModel item = historyData.HistoryList[i];
                if (item.DisplayRevisionNo > newHistory.DisplayRevisionNo)
                {
                    index = i;
                    break;
                }
            }
            if (historyData.HistoryList.Count >= Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE)
            {
                int decreaseAmount = historyData.HistoryList.Count + 1 - Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE;
                if (index != -1 && index <= decreaseAmount)
                {
                    newHistory.DisplayIndex = 0;
                }
                else
                    newHistory.DisplayIndex = (index == -1) ? Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE : index + 1;
                if (index == -1)
                    historyData.HistoryList.Add(newHistory);
                else
                    historyData.HistoryList.Insert(index, newHistory);
                // No.の更新
                if (index == -1)
                {
                    for (int i = decreaseAmount - 1; i < historyData.HistoryList.Count; i++)
                        historyData.HistoryList[i].DisplayIndex = i - decreaseAmount + 1;
                }
                else
                    for (int i = 0; i < historyData.HistoryList.Count; i++)
                        historyData.HistoryList[i].DisplayIndex = i < decreaseAmount ? 0 : i - decreaseAmount + 1;
            }
            else
            {
                if (index == -1)
                    index = historyData.HistoryList.Count;
                newHistory.DisplayIndex = index + 1;
                historyData.HistoryList.Insert(index, newHistory);
                // No.の更新
                for (int i = index + 1; i < historyData.HistoryList.Count; i++)
                    historyData.HistoryList[i].DisplayIndex = i + 1;
            }
            if (newHistory.DisplayIndex > 0)
            {
                using (Transaction t = new Transaction(pcDoc, Properties.Resources.TRANS_SET_CHANGE_HISTORY))
                {
                    t.Start();
                    for (int i = 0; i < historyData.HistoryList.Count; i++)
                    {
                        PcColumnPlanHistoryItemViewModel item = historyData.HistoryList[i];
                        if (item.DisplayIndex > 0)
                        {
                            // 履歴を表示
                            XYZ loc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1];
                            Element note = pcDoc.GetElement(new ElementId(item.HistoryItemId));
                            if (note == null)
                            {
                                TextNote historyNote = TextNote.Create(pcDoc, sheet.Id, loc, item.DisplayContent, element.Id);
                                historyNote.VerticalAlignment = VerticalTextAlignment.Middle;
                                historyNote.HorizontalAlignment = HorizontalTextAlignment.Left;
                                item.HistoryItemId = historyNote.Id.IntegerValue;
                            }
                            else
                            {
                                if (note.IsHidden(sheet))
                                    sheet.UnhideElements(new ElementId[] { new ElementId(item.HistoryItemId) });
                                TextNote txtNote = note as TextNote;
                                if (!Utilities.IsNearlyEqual(txtNote.Coord, loc))
                                {
                                    // 一覧での順番が変更
                                    ElementTransformUtils.MoveElement(pcDoc, new ElementId(item.HistoryItemId), loc - txtNote.Coord);
                                }
                            }
                            Element no = pcDoc.GetElement(new ElementId(item.RevisionNoId));
                            // 現状（過去）位置
                            XYZ currentLoc = GeomUtilities.ConvertToXYZ(item.RevisionNoLoc);
                            /*if (currentLoc == null && (item.Index - 1 >= 0) && (item.Index - 1 < Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE))
                                currentLoc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.Index - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);*/
                            // 現状（過去）デフォルト位置（移動しない）
                            XYZ defaultCurrentLoc = null;
                            if ((item.Index - 1 >= 0) && (item.Index - 1 < Const.PCCOLUMNPLAN_CHANGEHISTORY_MAXSIZE))
                                defaultCurrentLoc = Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.Index - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0);
                            // 新規位置
                            loc = item.RevisionNoLoc == null || item.Index == 0 || (item.Index != item.DisplayIndex && Utilities.IsNearlyEqual(currentLoc, defaultCurrentLoc))
                                        ? Const.PCCOLUMNPLAN_CHANGEHISTORYCONTENT_LOCATION[item.DisplayIndex - 1] - new XYZ(Const.PCCOLUMNPLAN_HISTORYNO_LOCATION, 0, 0)
                                        : GeomUtilities.ConvertToXYZ(item.RevisionNoLoc);
                            if (no == null)
                            {
                                // 履歴番号が削除された
                                FamilyInstance historyNo = pcDoc.Create.NewFamilyInstance(loc, historyNoSymbol, sheet);
                                historyNo.LookupParameter(Const.PCCOLUMNPLAN_HISTORYNO_PARAM).Set(item.DisplayRevisionNo.ToString());
                                item.RevisionNoId = historyNo.Id.IntegerValue;
                                item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                            }
                            else
                            {
                                if (no.IsHidden(sheet))
                                    sheet.UnhideElements(new ElementId[] { new ElementId(item.RevisionNoId) });
                                if (!Utilities.IsNearlyEqual(loc, currentLoc))
                                {
                                    if (currentLoc == null)
                                        ElementTransformUtils.MoveElement(pcDoc, new ElementId(item.RevisionNoId), loc - ((LocationPoint)no.Location).Point);
                                    else
                                        ElementTransformUtils.MoveElement(pcDoc, new ElementId(item.RevisionNoId), loc - currentLoc);
                                    item.RevisionNoLoc = GeomUtilities.ConvertFromXYZ(loc);
                                }
                            }
                        }
                        else
                        {
                            // 履歴を非表示
                            if (item.HistoryIndex > 0)
                            {
                                Element note = pcDoc.GetElement(new ElementId(item.HistoryItemId));
                                if (note != null && !note.IsHidden(sheet))
                                    sheet.HideElements(new ElementId[] { note.Id });
                                Element no = pcDoc.GetElement(new ElementId(item.RevisionNoId));
                                if (no != null && !no.IsHidden(sheet))
                                    sheet.HideElements(new ElementId[] { no.Id });
                            }
                        }
                        //item.DisplayIndex = item.Index;
                        item.HistoryIndex = i + 1;
                    }
                    t.Commit();
                }
            }
            App.thisApp.FsrpcHistoryData.SetHistoryData(pcDoc, historyData);
            return true;
        }

        public static PcColumnPlanHistoryDataViewModel DeepCopy(PcColumnPlanHistoryDataViewModel src, RevisionDataViewModel revisionList, Dictionary<int, string> dic)
        {
            if (src == null)
                return null;            
            PcColumnPlanHistoryDataViewModel newObj = new PcColumnPlanHistoryDataViewModel()
            {
                RevisionData = RevisionDataViewModel.DeepCopy(revisionList),
                CurrentRevisionNo = src.CurrentRevisionNo,
                LastUpdated = src.LastUpdated,
            };
            for (int i = 0; i < src.HistoryList.Count; i++)
            {
                PcColumnPlanHistoryItemViewModel item = src.HistoryList[i];
                PcColumnPlanHistoryItemViewModel addItem = new PcColumnPlanHistoryItemViewModel()
                {
                    CreatedDate = item.CreatedDate,
                    Description = item.Description,
                    DisplayIndex = item.DisplayIndex,
                    DisplayRevisionNo = item.DisplayRevisionNo,
                    HistoryIndex = item.HistoryIndex,
                    HistoryItemId = item.HistoryItemId,
                    Index = item.DisplayIndex,
                    IsAutoHistoryItem = item.IsAutoHistoryItem,
                    RevisionDate = item.RevisionDate,
                    RevisionDic = dic,
                    RevisionNo = item.RevisionNo,
                    RevisionNoId = item.RevisionNoId,
                };
                if (item.RevisionNoLoc != null)
                    addItem.RevisionNoLoc = new double[]
                    {
                        item.RevisionNoLoc[(int)GeomUtilities.XYZ_INDEX.X],
                        item.RevisionNoLoc[(int)GeomUtilities.XYZ_INDEX.Y],
                        item.RevisionNoLoc[(int)GeomUtilities.XYZ_INDEX.Z],
                    };
                newObj.HistoryList.Add(addItem);
            }
            return newObj;
        }

        public static PcColumnPlanHistoryDataViewModel CreateTestData(string groupName = null)
        {
            Dictionary<int, DateTime> revDic = RevisionDataViewModel.CreateTestRevDic();
            PcColumnPlanHistoryDataViewModel historyData = new PcColumnPlanHistoryDataViewModel()
            {
                CurrentRevisionNo = 3,
                LastUpdated = Utils.DateTimeUtilities.GetCurrentDateTime(),
            };
            string name = groupName == null ? string.Empty : string.Format("グループ{0}：", groupName);
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 0,
                HistoryIndex = -1,
                IsAutoHistoryItem = false,
                Description = string.Format("{0}({1})申請図作成フラグをオンに変更", name, 1),
                RevisionNo = 1,
                DisplayRevisionNo = 1,
                RevisionDate = revDic[1].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 0,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})避雷導体用電線を追加", name, 2),
                RevisionNo = 1,
                DisplayRevisionNo = 1,
                RevisionDate = revDic[1].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 0,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})インサート13を変更", name, 3),
                RevisionNo = 2,
                DisplayRevisionNo = 2,
                RevisionDate = revDic[2].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 1,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})インサート13を削除", name, 4),
                RevisionNo = 2,
                DisplayRevisionNo = 2,
                RevisionDate = revDic[2].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 2,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})避雷導体用電線を変更", name, 5),
                RevisionNo = 2,
                DisplayRevisionNo = 2,
                RevisionDate = revDic[2].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 3,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})避雷導体用電線を削除", name, 6),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 4,
                HistoryIndex = -1,
                IsAutoHistoryItem = false,
                Description = string.Format("{0}({1})履歴番号を移動", name, 7),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 5,
                HistoryIndex = -1,
                IsAutoHistoryItem = false,
                Description = string.Format("{0}({1})履歴内容を変更", name, 8),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 6,
                HistoryIndex = -1,
                IsAutoHistoryItem = false,
                Description = string.Format("{0}({1})履歴内容を削除", name, 9),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 7,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})柱メンバーCX1Y5が追加", name, 10),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            historyData.HistoryList.Add(new PcColumnPlanHistoryItemViewModel()
            {
                DisplayIndex = 8,
                HistoryIndex = -1,
                IsAutoHistoryItem = true,
                Description = string.Format("{0}({1})C101部材図からC101-a部材図を分割", name, 11),
                RevisionNo = 3,
                DisplayRevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            return historyData;
        }
    }
}
