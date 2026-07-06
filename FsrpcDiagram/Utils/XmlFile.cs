using System;
using System.IO;
using System.Xml;
using Autodesk.Revit.DB;

namespace FsrpcDiagram.Utils
{
	/// <summary>
	/// XML読み書き基礎クラス
	/// </summary>
	class XmlFile
	{
		protected const string BOOL_TRUE = "True";
		protected const string BOOL_FALSE = "False";

		/// <summary>
		/// 属性追加(string)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlAttribute AppendAttribute(XmlDocument doc, XmlElement parent, string name, string value)
		{
			XmlAttribute attr = doc.CreateAttribute(name);
			attr.InnerText = value;

			parent.Attributes.Append(attr);

			return attr;
		}

		/// <summary>
		/// 属性追加(int)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlAttribute AppendAttribute(XmlDocument doc, XmlElement parent, string name, int value)
		{
			string str = value.ToString();
			return AppendAttribute(doc, parent, name, str);
		}

		/// <summary>
		/// 属性追加(double)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlAttribute AppendAttribute(XmlDocument doc, XmlElement parent, string name, double value)
		{
			string str = value.ToString();
			return AppendAttribute(doc, parent, name, str);
		}

		/// <summary>
		/// 属性追加(bool)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlAttribute AppendAttribute(XmlDocument doc, XmlElement parent, string name, bool value)
		{
			string str = value ? BOOL_TRUE : BOOL_FALSE;
			return AppendAttribute(doc, parent, name, str);
		}

		/// <summary>
		/// 要素追加(string)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlElement AppendElement(XmlDocument doc, XmlElement parent, string name, string value = null)
		{
			XmlElement elem = doc.CreateElement(name);
			if (value != null)
				elem.InnerText = value;
			parent.AppendChild(elem);
			return elem;
		}

		/// <summary>
		/// 要素追加(int)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlElement AppendElement(XmlDocument doc, XmlElement parent, string name, int value)
		{
			string str = value.ToString();
			return AppendElement(doc, parent, name, str);
		}

		/// <summary>
		/// 要素追加(double)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlElement AppendElement(XmlDocument doc, XmlElement parent, string name, double value)
		{
			string str = value.ToString();
			return AppendElement(doc, parent, name, str);
		}

		/// <summary>
		/// 要素追加(bool)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlElement AppendElement(XmlDocument doc, XmlElement parent, string name, bool value)
		{
			string str = value ? BOOL_TRUE : BOOL_FALSE;
			return AppendElement(doc, parent, name, str);
		}

		/// <summary>
		/// 要素追加(DateTime)
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="parent"></param>
		/// <param name="name"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		protected XmlElement AppendElement(XmlDocument doc, XmlElement parent, string name, DateTime value)
		{
			string str = value.ToString();
			return AppendElement(doc, parent, name, str);
		}

		/// <summary>
		/// 要素取得(string)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected string GetElementAsString(XmlNode parent, string strElem)
		{
			string str = "";
			XmlNode node = parent.SelectSingleNode(strElem);
			if (node == null)
				return str;

			str = node.InnerText;
			return str;
		}

		/// <summary>
		/// 要素取得(int)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected int GetElementAsInt(XmlNode parent, string strElem)
		{
			int iValue = 0;
			string str = GetElementAsString(parent, strElem);
			if (str == "")
				return iValue;

			iValue = int.Parse(str);
			return iValue;
		}

		/// <summary>
		/// 要素取得(Hex)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected int GetElementAsHex(XmlNode parent, string strElem)
		{
			int iValue = 0;
			string str = GetElementAsString(parent, strElem);
			if (str == "")
				return iValue;

			iValue = int.Parse(str, System.Globalization.NumberStyles.AllowHexSpecifier);
			return iValue;
		}

		/// <summary>
		/// 要素取得(double)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected double GetElementAsDouble(XmlNode parent, string strElem)
		{
			double dValue = 0;
			string str = GetElementAsString(parent, strElem);
			if (str == "")
				return dValue;
			dValue = double.Parse(str);
			return dValue;
		}

		/// <summary>
		/// 要素取得(bool)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected bool GetElementAsBool(XmlNode parent, string strElem)
		{
			bool bValue = false;

			string str = GetElementAsString(parent, strElem);
			bValue = (str == BOOL_TRUE);

			return bValue;
		}

		/// <summary>
		/// 要素取得(DateTime)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected DateTime GetElementAsDateTime(XmlNode parent, string strElem)
		{
			string str = GetElementAsString(parent, strElem);
			DateTime value = new DateTime();
			if (!DateTime.TryParse(str, out value))
				value = DateTime.MinValue;

			return value;
		}

		/// <summary>
		/// 要素取得(ElementId)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strElem"></param>
		/// <returns></returns>
		protected ElementId GetElementAsElementId(XmlNode parent, string strElem)
		{
			int iValue = 0;
			string str = GetElementAsString(parent, strElem);
			if (str == "")
				return new ElementId(iValue);

			iValue = int.Parse(str);
			return new ElementId(iValue);
		}

		protected string GetValueAsString(XmlNode node)
		{
			string str = "";
			if (node == null)
				return str;

			str = node.InnerText;
			return str;
		}

		protected ElementId GetValueAsElementId(XmlNode node)
		{
			int iValue = 0;
			string str = GetValueAsString(node);
			if (str == "")
				return new ElementId(iValue);

			int.TryParse(str, out iValue);

			return new ElementId(iValue);
		}

		/// <summary>
		/// 16進数をint型で取得
		/// </summary>
		/// <param name="node"></param>
		/// <returns></returns>
		protected int GetValueAsHex(XmlNode node)
		{
			int iValue = 0;
			string str = node.InnerText;
			if (str == "")
				return iValue;

			iValue = int.Parse(str, System.Globalization.NumberStyles.AllowHexSpecifier);
			return iValue;
		}

		/// <summary>
		/// 属性取得(string)
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strAttr"></param>
		/// <returns></returns>
		protected string GetAttributeAsString(XmlNode parent, string strAttr)
		{
			string str = parent.Attributes.GetNamedItem(strAttr).InnerText;
			return str;
		}

		/// <summary>
		/// 属性取得(int)
		/// エラーだったら0を返す
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strAttr"></param>
		/// <returns></returns>
		protected int GetAttributeAsInt(XmlNode parent, string strAttr)
		{
			int iValue = 0;
			string str = GetAttributeAsString(parent, strAttr);

			if (str == "")
				return iValue;

			int.TryParse(str, out iValue);

			return iValue;
		}

		/// <summary>
		/// 属性取得(double)
		/// エラーだったら0を返す
		/// </summary>
		/// <param name="parent"></param>
		/// <param name="strAttr"></param>
		/// <returns></returns>
		protected double GetAttributAsDouble(XmlNode parent, string strAttr)
		{
			double dValue = 0;
			string str = GetAttributeAsString(parent, strAttr);

			if (str == "")
				return dValue;

			double.TryParse(str, out dValue);

			return dValue;
		}

		/// <summary>
		/// XMLファイルを開く
		/// </summary>
		protected bool OpenFile(string fileFullPath, string elemRoot, out XmlDocument xmlDoc, out XmlElement root)
		{
			xmlDoc = new XmlDocument();
			root = null;

			if (!File.Exists(fileFullPath))
				return false;
			try
			{
				xmlDoc.Load(fileFullPath);
			}
			catch (Exception e)
			{
				Utilities.ShowExceptionMessage(e.Message);
				return false;
			}

			root = xmlDoc.DocumentElement;
			if (root.Name != elemRoot)
				return false;

			return true;
		}
	}
}
