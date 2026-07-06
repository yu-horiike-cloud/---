using FsrpcDiagram.Utils;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Linq;

namespace FsrpcDiagram.UI.ViewModel
{
    [DataContract]
    public class RevisionDataViewModel : BaseViewModel
    {
        int _currentRevision;
        [DataMember(Name = nameof(CurrentRevision))]
        public int CurrentRevision
        {
            get { return _currentRevision; }
            set
            {
                _currentRevision = value;
                OnPropertyChanged(nameof(CurrentRevision));
            }
        }
        List<RevisionItemViewModel> _revisionList;
        [DataMember(Name = nameof(RevisionList))]
        public List<RevisionItemViewModel> RevisionList
        {
            get { return _revisionList; }
            set
            {
                _revisionList = value;
                OnPropertyChanged(nameof(RevisionList));
            }
        }

        string _lastUpdated;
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


        public RevisionDataViewModel()
        {
            CurrentRevision = 0;
            RevisionList = new List<RevisionItemViewModel>();
            LastUpdated = DateTimeUtilities.GetCurrentDateTime();
        }

        public static string GetRevisionDate(RevisionDataViewModel revData)
        {
            if (revData == null)
                return string.Empty;
            foreach (RevisionItemViewModel rev in revData.RevisionList)
                if (rev.RevisionNo == revData.CurrentRevision)
                    return rev.RevisionDate;
            return string.Empty;
        }

        public static Dictionary<int, string> GetRevDic(RevisionDataViewModel revData)
        {
            Dictionary<int, string> dic = new Dictionary<int, string>();
            if (revData.RevisionList != null)
                foreach (RevisionItemViewModel item in revData.RevisionList)
                    dic.Add(item.RevisionNo, item.RevisionDate);
            return dic;
        }

        public static RevisionDataViewModel DeepCopy(RevisionDataViewModel src)
        {
            if (src == null)
                return null;
            RevisionDataViewModel newObj = new RevisionDataViewModel()
            {
                CurrentRevision = src.CurrentRevision,
                LastUpdated = src.LastUpdated,
            };
            for (int i = 0; i < src.RevisionList.Count; i++)
            {
                RevisionItemViewModel item = src.RevisionList[i];
                newObj.RevisionList.Add(new RevisionItemViewModel()
                {
                    CurrentVersion = item.CurrentVersion,
                    DisplayIndex = item.DisplayIndex,
                    RevisionDate = item.RevisionDate,
                    RevisionNo = item.RevisionNo,
                });
            }
            return newObj;
        }

        public static bool IsSameRevDic(RevisionDataViewModel revData1, Dictionary<int, string> dic2)
        {
            Dictionary<int, string> dic1 = GetRevDic(revData1);
            if (dic1.Count != dic2.Count)
                return false;
            for (int i = 0; i < dic1.Count; i++)
            {
                if (dic1.ElementAt(i).Key != dic2.ElementAt(i).Key
                    || dic1.ElementAt(i).Value != dic2.ElementAt(i).Value)
                    return false;
            }
            return true;
        }

        public static bool IsSameRevData(RevisionDataViewModel obj1, RevisionDataViewModel obj2)
        {
            if ((obj1 == null && obj2 != null)
                || (obj1 != null && obj2 == null))
                return false;
            if (obj1.CurrentRevision != obj2.CurrentRevision || obj1.RevisionList.Count != obj2.RevisionList.Count)
                return false;
            for (int i = 0; i < obj1.RevisionList.Count; i++)
            {
                if (obj1.RevisionList[i].RevisionNo != obj2.RevisionList[i].RevisionNo
                    || obj1.RevisionList[i].RevisionDate != obj2.RevisionList[i].RevisionDate)
                    return false;
            }
            return true;
        }

        public static Dictionary<int, DateTime> CreateTestRevDic()
        {
            return new Dictionary<int, DateTime>()
            {
                { 1, new DateTime(2021, 1, 1) },
                { 2, new DateTime(2021, 1, 18) },
                { 3, new DateTime(2021, 2, 3) },
                { 4, new DateTime(2021, 2, 22) },
                { 5, new DateTime(2021, 3, 17) },
                { 6, new DateTime(2021, 3, 29) },
                { 7, new DateTime(2021, 4, 8) },
                { 8, new DateTime(2021, 4, 20) },
            };
        }

        public static RevisionDataViewModel CreateTestData()
        {
            Dictionary<int, DateTime> revDic = RevisionDataViewModel.CreateTestRevDic();
            RevisionDataViewModel revisionData = new RevisionDataViewModel()
            {
                LastUpdated = DateTimeUtilities.GetCurrentDateTime(),
                CurrentRevision = 3,
            };
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 1,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 1,
                RevisionDate = revDic[1].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 2,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 2,
                RevisionDate = revDic[2].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 3,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 3,
                RevisionDate = revDic[3].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 4,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 4,
                RevisionDate = revDic[4].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 5,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 5,
                RevisionDate = revDic[5].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 6,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 6,
                RevisionDate = revDic[6].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 7,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 7,
                RevisionDate = revDic[7].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            revisionData.RevisionList.Add(new RevisionItemViewModel()
            {
                DisplayIndex = 8,
                CurrentVersion = revisionData.CurrentRevision,
                RevisionNo = 8,
                RevisionDate = revDic[8].ToString(Properties.Resources.FORMAT_HISTORYDATA_DISPLAYDATE),
            });
            return revisionData;
        }
    }

    [DataContract]
    public class RevisionItemViewModel : BaseViewModel
    {
        int _currentVersion;
        public int CurrentVersion
        {
            get { return _currentVersion; }
            set
            {
                _currentVersion = value;
                OnPropertyChanged(nameof(CurrentVersion));
                OnPropertyChanged(nameof(IsDeletable));
            }
        }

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

        string _revisionDate;
        [DataMember(Name = nameof(RevisionDate))]
        public string RevisionDate
        {
            get { return _revisionDate; }
            set
            {
                _revisionDate = value;
                OnPropertyChanged(nameof(RevisionDate));
            }
        }

        public bool IsDeletable
        {
            get { return _revisionNo > _currentVersion; }
        }
    }
}
