using System.Windows.Controls;

namespace FsrpcDiagram.UI.Validation
{
	public class IntValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
		{
			if (!int.TryParse(value.ToString(), out int iVal))
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_INTVAL_ANY);

			return new ValidationResult(true, null);
		}
	}

	public class IntBiggerThanZeroValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
		{
			if (!int.TryParse(value.ToString(), out int iVal) || iVal <= 0)
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_INTVAL_BIGGERTHANZERO);

			return new ValidationResult(true, null);
		}
	}

	public class IntBiggerThanOrEqualZeroValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
		{
			if (!int.TryParse(value.ToString(), out int iVal) || iVal < 0)
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_INTVAL_BIGGERTHANOREQUALZERO);

			return new ValidationResult(true, null);
		}
	}

	///// <summary>
	///// 曲げRのvalidationルール：3～5
	///// </summary>
	//public class IntBendingRadiusValidationRule : ValidationRule
	//{
	//	public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
	//	{
	//		if (!int.TryParse(value.ToString(), out int iVal) || 
	//			iVal < Utils.Const.BENDINGRADIUS_MINVALUE ||
	//			iVal > Utils.Const.BENDINGRADIUS_MAXVALUE)
	//			return new ValidationResult(false, string.Format(Properties.Resources.ERRTOOLTIP_INTVAL_RANGE, Utils.Const.BENDINGRADIUS_MINVALUE, Utils.Const.BENDINGRADIUS_MAXVALUE));

	//		return new ValidationResult(true, null);
	//	}
	//}
}
