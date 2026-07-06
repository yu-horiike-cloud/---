using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.Runtime.Serialization;
using static FsrpcDiagram.Utils.Const;

namespace FsrpcDiagram.UI.ViewModel
{
	/// <summary>
	/// 先付部品
	/// </summary>
	[DataContract]
	public class AttachedPartModel : BaseViewModel
	{
		/// <summary>
		/// ファイルパス
		/// </summary>
		string _path;
		[DataMember(Name = nameof(Path))]
		public string Path
		{
			get { return _path; }
			set
			{
				_path = value;
				OnPropertyChanged(nameof(Path));
			}
		}

		/// <summary>
		/// ファミリ名
		/// </summary>
		string _familyName;
		[DataMember(Name = nameof(FamilyName))]
		public string FamilyName
		{
			get { return _familyName; }
			set
			{
				_familyName = value;
				OnPropertyChanged(nameof(FamilyName));
			}
		}

		/// <summary>
		/// タイプ名
		/// </summary>
		string _typeName;
		[DataMember(Name = nameof(TypeName))]
		public string TypeName
		{
			get { return _typeName; }
			set
			{
				_typeName = value;
				OnPropertyChanged(nameof(TypeName));
			}
		}

		/// <summary>
		/// 先付タイプ
		/// </summary>
		ATTACHEDPARTS_TYPE _attachedType;
		[DataMember(Name = nameof(AttachedType))]
		public ATTACHEDPARTS_TYPE AttachedType
		{
			get { return _attachedType; }
			set
			{
				_attachedType = value;
				OnPropertyChanged(nameof(AttachedType));
				OnPropertyChanged(nameof(AttachedTypeName));
			}
		}

		/// <summary>
		/// 先付タイプ名称
		/// </summary>
		public string AttachedTypeName
		{
			get { return ATTACHEDPARTS_TYPE_NAME[(int)AttachedType]; }
		}

		/// <summary>
		/// 納まり図ファミリファイルパス
		/// </summary>
		string _fittingImagePath;
		[DataMember(Name = nameof(FittingImagePath))]
		public string FittingImagePath
		{
			get { return _fittingImagePath; }
			set
			{
				_fittingImagePath = value;
				OnPropertyChanged(nameof(FittingImagePath));
			}
		}

		/// <summary>
		/// 納まり図ファミリ名
		/// </summary>
		string _fittingImageFamilyName;
		[DataMember(Name = nameof(FittingImageFamilyName))]
		public string FittingImageFamilyName
		{
			get { return _fittingImageFamilyName; }
			set
			{
				_fittingImageFamilyName = value;
				OnPropertyChanged(nameof(FittingImageFamilyName));
			}
		}	
	}

	class SetAttachedPartsViewModel : BaseViewModel
	{
		List<AttachedPartModel> _attachedPartsList;
		public List<AttachedPartModel> AttachedPartsList
		{
			get { return _attachedPartsList; }
			set
			{
				_attachedPartsList = value;
				OnPropertyChanged(nameof(AttachedPartsList));
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public SetAttachedPartsViewModel()
		{

		}
	}
}
