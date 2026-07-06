using System.Globalization;
using System.Windows.Controls;

namespace FsrpcDiagram.UI.Validation
{
	/// <summary>
	/// 任意の実数
	/// </summary>
	public class DoubleValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
		{
			if (!double.TryParse(value.ToString(), out double dVal))
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_DOUBLEVAL_ANY);		
			
			return new ValidationResult(true, null);
		}
	}

	/// <summary>
	/// 0より大きい実数(0を含まない)
	/// </summary>
	public class DoubleBiggerThanZeroValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, CultureInfo cultureInfo)
		{
			if (!double.TryParse(value.ToString(), out double dVal) || dVal <= 0)
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_DOUBLEVAL_BIGGERTHANZERO);

			return new ValidationResult(true, null);
		}
	}

	/// <summary>
	/// 0以上の実数(0を含む)
	/// </summary>
	public class DoubleBiggerThanOrEqualZeroValidationRule : ValidationRule
	{
		public override ValidationResult Validate(object value, CultureInfo cultureInfo)
		{
			if (!double.TryParse(value.ToString(), out double dVal) || dVal < 0)
				return new ValidationResult(false, Properties.Resources.ERRTOOLTIP_DOUBLEVAL_BIGGERTHANOREQUALZERO);

			return new ValidationResult(true, null);
		}
	}

}
