using System.Windows.Controls;

namespace FsrpcDiagram.UI.EditAttchedPartsDlgCtrl
{
	public static class EditAttachedPartsUtils
	{

		public static bool IsTextDoubleBiggerOrEqualToZero(TextBox textBox)
		{
			if (!IsTextDouble(textBox, out double val))
				return false;
			return val >= 0;
		}

		public static bool IsTextDoubleBiggerThanZero(TextBox textBox)
		{
			if (!IsTextDouble(textBox, out double val))
				return false;
			return val > 0;
		}

		public static bool IsTextDoubleInRange(TextBox textBox, double min, double max)
		{
			if (!IsTextDouble(textBox, out double val))
				return false;

			return val > min && val < max;
		}

		public static bool IsTextDouble(TextBox textBox, out double val)
		{
			return double.TryParse(textBox.Text, out val);
		}

		public static bool IsTextIntBiggerOrEqualToZero(TextBox textBox)
		{
			if (!IsTextInt(textBox, out int val))
				return false;
			return val >= 0;
		}

		public static bool IsTextIntBiggerThanZero(TextBox textBox, out int val)
		{
			if (!IsTextInt(textBox, out val))
				return false;
			return val > 0;
		}

		public static bool IsTextInt(TextBox textBox, out int val)
		{
			return int.TryParse(textBox.Text, out val);
		}


	}
}
