using FsrpcDiagram.Utils;
using System.Runtime.Serialization;

namespace FsrpcDiagram.Models
{
	[DataContract]
	class ColumnRebarModel
	{
	
	    // 250829
		/// <summary>
		/// 柱幅
		/// </summary>
		double _Width;
		[DataMember(Name = nameof(Width))]
		public double Width
		{
			get { return _Width; }
			set { _Width = value; }
		}

		/// <summary>
		/// 柱幅
		/// </summary>
		double _Depth;
		[DataMember(Name = nameof(Depth))]
		public double Depth
		{
			get { return _Depth; }
			set { _Depth = value; }
		}

		/// <summary>
		/// X方向の最大本数
		/// </summary>
		int _maxXCount;
		[DataMember(Name = nameof(MaxXCount))]
		public int MaxXCount
		{
			get { return _maxXCount; }
			set { _maxXCount = value; }
		}

		/// <summary>
		/// Y方向の最大本数
		/// </summary>
		int _maxYCount;
		[DataMember(Name = nameof(MaxYCount))]
		public int MaxYCount
		{
			get { return _maxYCount; }
			set { _maxYCount = value; }
		}

		/// <summary>
		/// 柱脚 X1段筋本数
		/// </summary>
		int _bottomX1Count;
		[DataMember(Name = nameof(BottomX1Count))]
		public int BottomX1Count
		{
			get { return _bottomX1Count; }
			set { _bottomX1Count = value; }
		}

		/// <summary>
		/// 柱脚 Y1段筋本数
		/// </summary>
		int _bottomY1Count;
		[DataMember(Name = nameof(BottomY1Count))]
		public int BottomY1Count
		{
			get { return _bottomY1Count; }
			set { _bottomY1Count = value; }
		}

		/// <summary>
		/// 柱脚 X2段筋本数
		/// </summary>
		int _bottomX2Count;
		[DataMember(Name = nameof(BottomX2Count))]
		public int BottomX2Count
		{
			get { return _bottomX2Count; }
			set { _bottomX2Count = value; }
		}

		/// <summary>
		/// 柱脚 Y2段筋本数
		/// </summary>
		int _bottomY2Count;
		[DataMember(Name = nameof(BottomY2Count))]
		public int BottomY2Count
		{
			get { return _bottomY2Count; }
			set { _bottomY2Count = value; }
		}

		/// <summary>
		/// 柱頭 X1段筋本数
		/// </summary>
		int _topX1Count;
		[DataMember(Name = nameof(TopX1Count))]
		public int TopX1Count
		{
			get { return _topX1Count; }
			set { _topX1Count = value; }
		}

		/// <summary>
		/// 柱頭 Y1段筋本数
		/// </summary>
		int _topY1Count;
		[DataMember(Name = nameof(TopY1Count))]
		public int TopY1Count
		{
			get { return _topY1Count; }
			set { _topY1Count = value; }
		}

		/// <summary>
		/// 柱頭 X2段筋本数
		/// </summary>
		int _topX2Count;
		[DataMember(Name = nameof(TopX2Count))]
		public int TopX2Count
		{
			get { return _topX2Count; }
			set { _topX2Count = value; }
		}

		/// <summary>
		/// 柱頭 Y2段筋本数
		/// </summary>
		int _topY2Count;
		[DataMember(Name = nameof(TopY2Count))]
		public int TopY2Count
		{
			get { return _topY2Count; }
			set { _topY2Count = value; }
		}

		/// <summary>
		/// 通し筋長さ
		/// </summary>
		double _throughLength;
		[DataMember(Name =  nameof(ThroughLength))]
		public double ThroughLength
		{
			get { return _throughLength; }
			set { _throughLength = value; }
		}

		/// <summary>
		/// 中止まり筋長さ
		/// </summary>
		double _cutoffLength;
		[DataMember(Name = nameof(CutoffLength))]
		public double CutoffLength
		{
			get { return _cutoffLength; }
			set { _cutoffLength = value; }
		}

		/// <summary>
		/// 補助筋X方向長さ
		/// </summary>
		double _subRebarLengthX;
		[DataMember(Name = nameof(SubRebarLengthX))]
		public double SubRebarLengthX
		{
			get { return _subRebarLengthX; }
			set { _subRebarLengthX = value; }
		}

		/// <summary>
		/// 補助筋Y方向長さ
		/// </summary>
		double _subRebarLengthY;
		[DataMember(Name = nameof(SubRebarLengthY))]
		public double SubRebarLengthY
		{
			get { return _subRebarLengthY; }
			set { _subRebarLengthY = value; }
		}

		/// <summary>
		/// 補助筋X方向下端
		/// </summary>
		double _subRebarBottomX;
		[DataMember(Name = nameof(SubRebarBottomX))]
		public double SubRebarBottomX
		{
			get { return _subRebarBottomX; }
			set { _subRebarBottomX = value; }
		}

		/// <summary>
		/// 補助筋Y方向下端
		/// </summary>
		double _subRebarBottomY;
		[DataMember(Name = nameof(SubRebarBottomY))]
		public double SubRebarBottomY
		{
			get { return _subRebarBottomY; }
			set { _subRebarBottomY = value; }
		}

		/// <summary>
		/// 補助筋柱頭本数
		/// </summary>
		int _subRebarTopCount;
		[DataMember(Name = nameof(SubRebarTopCount))]
		public int SubRebarTopCount
		{
			get { return _subRebarTopCount; }
			set { _subRebarTopCount = value; }
		}

		/// <summary>
		/// 補助筋柱脚本数
		/// </summary>
		int _subRebarBottomCount;
		[DataMember(Name = nameof(SubRebarBottomCount))]
		public int SubRebarBottomCount
		{
			get { return _subRebarBottomCount; }
			set { _subRebarBottomCount = value; }
		}

		/// <summary>
		/// 変換前の柱の層タイプ
		/// 最下層=1
		/// 中間階=2
		/// 最上層=3
		/// 最下層且つ最上層=4
		/// </summary>
		Const.LAYER_TYPE _originalLayerType;
		[DataMember(Name = nameof(OriginalLayerType))]
		public Const.LAYER_TYPE OriginalLayerType
		{
			get { return _originalLayerType; }
			set { _originalLayerType = value; }
		}

	}
}
