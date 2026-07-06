using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FsrpcDiagram.Models
{
	class DesignLinkColumnModel
	{

		/// <summary>
		/// 構造柱の位置
		/// </summary>
		public string LocationMark;

		/// <summary>
		/// コーナーガード右上
		/// </summary>
		public bool CornerA;

		/// <summary>
		/// コーナーガード右下
		/// </summary>
		public bool CornerB;

		/// <summary>
		/// コーナーガード左下
		/// </summary>
		public bool CornerC;

		/// <summary>
		/// コーナーガード左上
		/// </summary>
		public bool CornerD;

		/// <summary>
		/// コーナーガード高さ
		/// </summary>
		public double CornerHeight;
	}
}
