using Autodesk.Revit.DB;

namespace FsrpcDiagram.Utils
{
	internal class ConvertUtilities
	{
		/// <summary>
		/// ミリフィート換算
		/// </summary>
		/// <param name="milli"></param>
		/// <returns></returns>
		internal static double MilliToFeet(double milli)
		{
			double feet = UnitUtils.ConvertToInternalUnits(milli, UnitTypeId.Millimeters);
			return feet;
		}

		/// <summary>
		/// フィートミリ換算
		/// </summary>
		/// <param name="feet"></param>
		/// <returns></returns>
		internal static double FeetToMilli(double feet)
		{
			double milli = UnitUtils.Convert(feet, UnitTypeId.Feet, UnitTypeId.Millimeters);
			return milli;
		}
	}
}
