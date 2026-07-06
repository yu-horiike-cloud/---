using System;
using System.Runtime.InteropServices;

namespace FsrpcDiagram.Utils.ExcelCommon
{
    class ManageComObject
	{
		public static void ReleaseObject(object obj)
		{
			try
			{
				Marshal.FinalReleaseComObject(obj);
				obj = null;
			}
			catch (Exception ex)
			{
				obj = null;
				Utilities.ShowExceptionMessage(ex.Message, Utilities.GetMainWindowHandle());
			}
			finally
			{
				GC.Collect();
				GC.WaitForPendingFinalizers();
				GC.Collect();
				GC.WaitForPendingFinalizers();
			}
		}
	}
}
