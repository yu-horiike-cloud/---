using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FsrpcDiagram.Utils;

namespace FsrpcDiagram.ConvertModel.Updater
{
	/// <summary>
	/// モデル変換処理中に、構造基礎が柱と同時に動いた場合、その構造基礎の高さを戻す用のUpdater
	/// </summary>
	class StructuralFoundationUpdater : IUpdater
	{
		UpdaterId _uid;

		Dictionary<ElementId, double> _offfsetMap;

		List<ElementId> _editIdList;

		public StructuralFoundationUpdater(AddInId id)
		{
			_uid = new UpdaterId(id, new Guid("5FD49BD6-A6B5-4B19-9B9D-EDA889DE8707"));
		}

		public void SetOffsetMap(Dictionary<ElementId, double> offsetMap)
		{
			_offfsetMap = offsetMap;

			if(_editIdList != null)
			{
				_editIdList.Clear();
			}
			_editIdList = new List<ElementId>();
		}

		public void Execute(UpdaterData data)
		{
			Document doc = data.GetDocument();

			List<ElementId> ids = data.GetModifiedElementIds().ToList();

			foreach (ElementId id in ids)
			{
				FamilyInstance instance = doc.GetElement(id) as FamilyInstance;
				if (instance == null)
					continue;

				// 構造基礎のOffsetを戻す
				if(_offfsetMap != null &&
					_offfsetMap.ContainsKey(id) &&
					_editIdList.FindIndex(x => x == id) < 0)
				{
					Parameter param = instance.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM);
					if (!Utilities.IsNearlyEqual(param.AsDouble(), _offfsetMap[id]))
					{
						param.Set(_offfsetMap[id]);
						_editIdList.Add(id);
					}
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
			return nameof(StructuralFoundationUpdater);
		}
	}
}
