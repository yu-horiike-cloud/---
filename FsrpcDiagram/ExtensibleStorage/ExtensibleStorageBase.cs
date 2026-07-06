using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using System;
using System.Collections.Generic;

namespace FsrpcDiagram.ExtensibleStorage
{
    class ExtensibleStorageBase
    {
        protected readonly string VENDORID = "TechnoMaterial";

        protected Schema _schema;

        protected List<Field> FieldList;

        protected struct FieldInfo
        {
            public string Name;
            public string Desc;
            public Type Type;
        };

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="addinId"></param>
        /// <param name="filedStructs"></param>
        protected ExtensibleStorageBase(Guid addinId, Guid guid, string schemaName, FieldInfo[] fieldInfos)
        {
            // スキーマ作成
            SchemaBuilder schemaBuilder = new SchemaBuilder(guid);
            schemaBuilder.SetReadAccessLevel(AccessLevel.Public);
            schemaBuilder.SetWriteAccessLevel(AccessLevel.Application);

            foreach (FieldInfo fieldInfo in fieldInfos)
            {
                FieldBuilder builder = schemaBuilder.AddSimpleField((fieldInfo.Name), fieldInfo.Type);
                builder.SetDocumentation(fieldInfo.Desc);
            }

            schemaBuilder.SetVendorId(VENDORID);
            schemaBuilder.SetApplicationGUID(addinId);

            schemaBuilder.SetSchemaName(schemaName);
            _schema = schemaBuilder.Finish();

            // フィールド保存
            FieldList = new List<Field>();
            foreach (FieldInfo fieldInfo in fieldInfos)
            {
                FieldList.Add(_schema.GetField(fieldInfo.Name));
            };
        }

        /// <summary>
        /// エンティティ取得
        /// </summary>
        /// <param name="elem"></param>
        /// <param name="bMakeIfnotExist"></param>
        /// <returns></returns>
        protected Entity GetEntity(Element elem, bool bMakeIfnotExist = true)
        {
            Entity entity = elem.GetEntity(_schema);

            if (bMakeIfnotExist &&
                (entity == null || entity.Schema == null))
            {
                // エンティティ作成
                entity = new Entity(_schema);
            }

            return entity;
        }
    }
}
