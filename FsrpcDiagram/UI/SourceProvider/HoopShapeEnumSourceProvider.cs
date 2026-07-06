using System.ComponentModel;

namespace FsrpcDiagram.UI.SourceProvider
{
	/// <summary>
	/// 帯筋：形状
	/// </summary>
	public enum HOOPSHAPE_TYPE
	{
		[Description("中子筋")]
		TIE = 0,            // 中子筋

		[Description("溶接閉鎖型")]
		CLOSE = 1,          // 溶接閉鎖型
	}

	public class HoopShapeEnumSourceProvider : EnumSourceProvider<HOOPSHAPE_TYPE> { }

}
