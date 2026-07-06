using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FsrpcDiagram.Utils;
using FsrpcDiagram.UI.ViewModel;
using FsrpcDiagram.Models;

namespace FsrpcDiagram.ManagePcColumnPlan
{
	public class PcColumnPlanOpeationBase
	{
		/// <summary>
		/// 部材図ドキュメント
		/// </summary>
		protected Document _doc;

		/// <summary>
		/// PCa柱インスタンス
		/// </summary>
		protected FamilyInstance _column;

		List<AttachedPartModel> _attachedPartsList;
		protected List<AttachedPartModel> AttachedPartModels
		{
			get
			{
				return _attachedPartsList;
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="doc"></param>
		public PcColumnPlanOpeationBase(Document doc)
		{
			_doc = doc;
			_column = Utilities.GetFamilyInstanceList(_doc, BuiltInCategory.OST_StructuralColumns, Const.PCCOLUMNPLAN_COLUMN_FAMILYNAME).First();
			_attachedPartsList = App.thisApp.FsrpcConstructionData.GetAttachedPartsInfo(_doc);
		}

		protected List<FamilyInstance> GetInsertInstanceList()
		{			
			List<AttachedPartModel> insertList = _attachedPartsList.FindAll(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.INSERT);
			try
			{
				FilteredElementCollector collector = new FilteredElementCollector(_doc).OfCategory(BuiltInCategory.OST_GenericModel).WhereElementIsNotElementType();

				return (from FamilyInstance instance in collector
						where (insertList.FindIndex(x => x.FamilyName == instance.Symbol.FamilyName && x.TypeName == instance.Symbol.Name) >= 0 &&
						instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE) != null && instance.LookupParameter(Const.ATTACHEDPARTS_PARAM_HOSTFACE).AsString() != string.Empty)
						select instance).ToList();
			}
			catch (Exception)
			{
				return null;
			}
		}

		protected List<FamilyInstance> GetCornerguardList()
		{
			AttachedPartModel cornerguardData = _attachedPartsList.Find(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CORNERGUARD);
			try
			{
				FilteredElementCollector collector = new FilteredElementCollector(_doc).OfCategory(BuiltInCategory.OST_GenericModel).WhereElementIsNotElementType();

				return (from FamilyInstance instance in collector
						where (cornerguardData.FamilyName == instance.Symbol.FamilyName && cornerguardData.TypeName == instance.Symbol.Name)
						select instance).ToList();
			}
			catch (Exception)
			{
				return null;
			}
		}

		protected FamilyInstance GetConductor()
		{
			AttachedPartModel conductorData = _attachedPartsList.Find(x => x.AttachedType == Const.ATTACHEDPARTS_TYPE.CONDUCTOR);
			try
			{
				FilteredElementCollector collector = new FilteredElementCollector(_doc).OfCategory(BuiltInCategory.OST_ElectricalEquipment).WhereElementIsNotElementType();

				return (from FamilyInstance instance in collector
						where (conductorData.FamilyName == instance.Symbol.FamilyName && conductorData.TypeName == instance.Symbol.Name)
						select instance).FirstOrDefault();
			}
			catch (Exception)
			{
				return null;
			}
		}

		protected double GetOffset(PcColumnPlanColumnModel columnData)
		{
			double offset = 0;
			if (columnData.IsSplitTopColumn)
			{
				// 分割されている柱の上層柱→「分割高さ」+「床クリアランス」*2 -15mm
				offset =
					columnData.Column.LookupParameter(Const.KEYPLAN_PARAM_SPLITHEIGHT).AsDouble() +
					columnData.MarkSetting.SlabClearanceInternalUnits * 2 - UnitUtils.ConvertToInternalUnits(Const.MARK_SLABCLEARANCE_DEFAULT, UnitTypeId.Millimeters);
			}
			else
			{
				// 分割されていない、もしくは下層柱→「床クリアランス」-15mm
				offset = columnData.MarkSetting.SlabClearanceInternalUnits - UnitUtils.ConvertToInternalUnits(Const.MARK_SLABCLEARANCE_DEFAULT, UnitTypeId.Millimeters);
			}
			return offset;
		}



	}
}
