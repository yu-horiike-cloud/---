using Autodesk.Revit.DB;
using FsrpcDiagram.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;

namespace FsrpcDiagram.UI.ViewModel
{
    public class PcColumnPlanMemberViewModel : BaseViewModel
    {
        string _pcName;
        public string PcName
        {
            get { return _pcName; }
            set
            {
                _pcName = value;
                OnPropertyChanged(nameof(PcName));
            }
        }

        ElementId _columnElemId;
        public ElementId ColumnElemId
        {
            get { return _columnElemId; }
            set
            {
                _columnElemId = value;
                //OnPropertyChanged(nameof(ColumnElemId));
            }
        }
    }

    [DataContract]
    public class PcColumnPlanViewModel : BaseViewModel
    {
        bool _isSelected;
        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
                if (Parent != null)
                {
                    Parent.UpdatePrintEnable();
                    Parent.UpdateSingleSeleted();
                }
            }
        }

        string _filePath;
        [DataMember(Name = nameof(FilePath))]
        public string FilePath
        {
            get { return _filePath; }
            set
            {
                _filePath = value;
                OnPropertyChanged(nameof(FilePath));
                OnPropertyChanged(nameof(DiagramId));

            }
        }

        [DataMember(Name = nameof(DiagramId))]
        public string DiagramId
        {
            get
            {
                return Path.GetFileNameWithoutExtension(FilePath);
            }
        }

        List<PcColumnPlanMemberViewModel> _memberList;
        public List<PcColumnPlanMemberViewModel> MemberList
        {
            get { return _memberList; }
            set
            {
                _memberList = value;
                OnPropertyChanged(nameof(MemberList));
            }
        }

        /*PcColumnPlanHistoryDataViewModel _history;
        public PcColumnPlanHistoryDataViewModel History
        {
            get { return _history; }
            set
            {
                _history = value;
                OnPropertyChanged(nameof(History));
            }
        }*/

        public ManagePcColumnPlanViewModel Parent;
    }

    public class ManagePcColumnPlanViewModel : BaseViewModel
    {
        Document _parentDoc;
        public Document ParentDoc
        {
            get { return _parentDoc; }
        }

        public List<PcColumnPlanGroupSaveModel> GroupList { get; set; }

        List<PcColumnPlanViewModel> _planList;
        public List<PcColumnPlanViewModel> PlanList
        {
            get { return _planList; }
            set
            {
                _planList = value;
                OnPropertyChanged(nameof(PlanList));
            }
        }

        /// <summary>
        /// 部材図リスト上で選択中の部材図ID→柱一覧表示用
        /// </summary>
        PcColumnPlanViewModel _currentSelect;
        public PcColumnPlanViewModel CurrentSelect
        {
            get { return _currentSelect; }
            set
            {
                _currentSelect = value;
                OnPropertyChanged(nameof(CurrentSelect));
            }
        }

        RevisionDataViewModel _revisionData;
        public RevisionDataViewModel RevisionData
        {
            get { return _revisionData; }
            set
            {
                _revisionData = value;
                OnPropertyChanged(nameof(RevisionData));
            }
        }

        /// <summary>
        /// 「印刷」ボタンの有効フラグ
        /// </summary>
        public bool IsPrintEnabled
        {
            get
            {
                if (PlanList == null || PlanList.Count == 0)
                    return false;
                return PlanList.FindAll(x => x.IsSelected).Count > 0;
            }
        }
        /// <summary>
        /// 「部材図履歴管理」ボタンの有効フラグ
        /// </summary>
        public bool IsManageHistoryEnabled
        {
            get
            {
                if (PlanList == null || PlanList.Count == 0)
                    return false;
                return PlanList.FindAll(x => x.IsSelected).Count == 1;
            }
        }

        public ManagePcColumnPlanViewModel(Document doc)
        {
            _parentDoc = doc;
            PlanList = new List<PcColumnPlanViewModel>();

            List<PcColumnPlanGroupSaveModel> pcColumnPlanList = App.thisApp.FsrpcRelDiagram.GetChildList(doc);
            GroupList = pcColumnPlanList;
            if (pcColumnPlanList == null)
                return;

            bool bHistoryFlg = Utils.Utilities.IsHistoryEnabled(doc);
            if (bHistoryFlg)
            {
                RevisionData = App.thisApp.FsrpcRevisionData.GetRevisionData(doc);
                if (RevisionData == null)
                    RevisionData = new RevisionDataViewModel();
            }

            foreach (PcColumnPlanGroupSaveModel pcColumnPlan in pcColumnPlanList)
            {
                List<PcColumnPlanMemberViewModel> memberList = new List<PcColumnPlanMemberViewModel>();
                foreach (int id in pcColumnPlan.ColumnIdList)
                {
                    Element column = doc.GetElement(new ElementId(id));
                    memberList.Add(new PcColumnPlanMemberViewModel()
                    {
                        ColumnElemId = column.Id,
                        PcName = Utils.ColumnUtilities.GetPcName(column as FamilyInstance),
                    });
                }

                PcColumnPlanViewModel plan = new PcColumnPlanViewModel()
                {
                    FilePath = pcColumnPlan.PcColumnFilePath,
                    Parent = this,
                    MemberList = memberList,
                };
                if (bHistoryFlg)
                {
                    Document pcDoc = doc.Application.OpenDocumentFile(Path.Combine(Utils.FileManager.GetPcColumnPlanFolder(doc.PathName), pcColumnPlan.PcColumnFilePath));
                    pcColumnPlan.HistoryData = App.thisApp.FsrpcHistoryData.GetHistoryData(pcDoc);
                    if (pcColumnPlan.HistoryData == null)
                    {
                        pcColumnPlan.HistoryData = new PcColumnPlanHistoryDataViewModel()
                        {
                            CurrentRevisionNo = RevisionData.CurrentRevision,
                        };
                    }
                    /*plan.History = App.thisApp.FsrpcHistoryData.GetHistoryData(pcDoc);
                    if (plan.History == null)
                        plan.History = new PcColumnPlanHistoryDataViewModel()
                        {
                            CurrentRevisionNo = RevisionData.CurrentRevision,
                        };*/
                    pcDoc.Close(false);
                }
                PlanList.Add(plan);
            }
            PlanList = PlanList.OrderBy(x => x.DiagramId).ToList();
        }

        public ManagePcColumnPlanViewModel()
        {
        }

        public void UpdateSingleSeleted()
        {
            OnPropertyChanged(nameof(IsManageHistoryEnabled));
        }

        public void UpdatePrintEnable()
        {
            OnPropertyChanged(nameof(IsPrintEnabled));
        }
    }
}
