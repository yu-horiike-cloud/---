using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;

namespace FsrpcDiagram.Utils.SelectionFilter
{
	class StructuralColumnSelectionFilter : ISelectionFilter
	{
		public bool AllowElement(Element elem)
		{
			return elem.Category != null && elem.Category.Id.IntegerValue == (int)BuiltInCategory.OST_StructuralColumns;
		}

		public bool AllowReference(Reference reference, XYZ position)
		{
			return false;
		}
	}

	class ConvertTartgetColumnSelectionFilter : ISelectionFilter
	{
		ElementId _baseLevelId;

		public ConvertTartgetColumnSelectionFilter(ElementId baseLevelId)
		{
			_baseLevelId = baseLevelId;
		}

		public bool AllowElement(Element elem)
		{
			bool bRet = elem.Category.Id.IntegerValue == (int)BuiltInCategory.OST_StructuralColumns &&
				elem.GetType() == typeof(FamilyInstance) &&
				Utilities.IsColumnConvertTarget(elem as FamilyInstance);

			if (_baseLevelId != null)
				bRet &= elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM).AsElementId() == _baseLevelId;

			return bRet;
		}

		public bool AllowReference(Reference reference, XYZ position)
		{
			return false;
		}

	}
}
