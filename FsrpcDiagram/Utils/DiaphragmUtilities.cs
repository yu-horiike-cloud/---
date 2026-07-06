using Autodesk.Revit.DB;

namespace FsrpcDiagram.Utils
{
	public static class DiaphragmUtilities
	{
		public static double GetThickness(Element diaphragm)
		{
			return 
				diaphragm.LookupParameter(Utils.Const.DIAPHRAGM_PARAM_BANDPLATETOP_HEIGHT).AsDouble() +
				diaphragm.LookupParameter(Utils.Const.DIAPHRAGM_PARAM_BANDPLATEBOTTOM_HEIGHT).AsDouble() +
				diaphragm.LookupParameter(Utils.Const.DIAPHRAGM_PARAM_STIFFENER_HEIGHT).AsDouble();
		}
		
		/// <summary>
		/// 上部レベル(梁の参照レベル)からのオフセット
		/// </summary>
		/// <param name="diaphragm"></param>
		/// <returns></returns>
		public static double GetOffsetFromRefLevel(Element diaphragm)
		{
			return -diaphragm.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble()
				+ diaphragm.LookupParameter(Const.DIAPHRAGM_PARAM_BANDPLATETOP_HEIGHT).AsDouble();

		}

		/// <summary>
		/// 上部レベル(梁の参照レベル)からのスチフナ上端オフセット
		/// </summary>
		/// <param name="diaphragm"></param>
		/// <returns></returns>
		public static double GetStiffenerTopOffsetFromRefLevel(Element diaphragm)
		{
			return -diaphragm.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM).AsDouble();
		}

		/// <summary>
		/// 上部レベル(梁の参照レベル)からのスチフナ下端オフセット
		/// </summary>
		/// <param name="diaphragm"></param>
		/// <returns></returns>
		public static double GetStiffenerBottomOffsetFromRefLevel(Element diaphragm)
		{
			return GetStiffenerTopOffsetFromRefLevel(diaphragm) -
				diaphragm.LookupParameter(Const.DIAPHRAGM_PARAM_STIFFENER_HEIGHT).AsDouble();
		}

	}
}
