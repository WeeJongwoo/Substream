using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public sealed class NodeSaveDataConverter : JsonConverter
{
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(NodeSaveData);
    }

    public override bool CanWrite => false;

    public override object ReadJson(
        JsonReader reader,
        Type objectType,
        object existingValue,
        JsonSerializer serializer)
    {
        JObject root = JObject.Load(reader);

        JToken token = root["NodeType"];

        if (token == null || token.Type != JTokenType.Integer)
        {
            throw new JsonSerializationException(
                "Invalid NodeType.");
        }

        ENodeType nodeType = (ENodeType)token.Value<int>();

        NodeSaveData node;

        switch (nodeType)
        {
            case ENodeType.Battle:
                node = new BattleNodeSaveData();
                break;

            case ENodeType.BossRest:
                node = new RestNodeSaveData();
                break;

            case ENodeType.Shop:
                node = new ShopNodeSaveData();
                break;

            case ENodeType.RandomEvent:
                node = new RandomEventNodeSaveData();
                break;

            default:
                throw new JsonSerializationException(
                    $"Unknown NodeType: {nodeType}");
        }

        using (JsonReader nodeReader = root.CreateReader())
        {
            serializer.Populate(nodeReader, node);
        }

        return node;
    }

    public override void WriteJson(
        JsonWriter writer,
        object value,
        JsonSerializer serializer)
    {
        throw new NotSupportedException();
    }
}

// Local-first. Steam Auto-Cloud syncs *.json; this class never uploads files.
public sealed class SaveManager
{
    private sealed class FileSchema
    {
        public string Name;
        public int Version;
        public readonly Dictionary<int, Func<JObject, JObject>> Migrations = new Dictionary<int, Func<JObject, JObject>>();
    }

    private readonly Dictionary<Type, FileSchema> m_schemas = new Dictionary<Type, FileSchema>();
    private readonly object m_ioLock = new object();
    private readonly string m_gameVersion;
    public string RootPath { get; }

    public SaveManager(string rootPath, string gameVersion)
    {
        RootPath = rootPath;
        m_gameVersion = gameVersion;
        Directory.CreateDirectory(RootPath);
        Register<PlayData>("PlayData.json", 1);
        Register<RogueLikeRunData>("RogueLikeRunData.json", 1);
        //Register<StoryProgressData>("StoryProgressData.json", 1);
        //Register<StoryRoguelikeRunData>("StoryRoguelikeRunData.json", 1);
        Register<RogueLiteSaveData>("RogueLiteRunData.json", 1);
        Register<ArchiveSaveData>("ArchiveSaveData.json", 1);
    }

    private void Register<T>(string name, int version) where T : SaveData
    {
        m_schemas.Add(typeof(T), new FileSchema { Name = name, Version = version });
    }

    // Register all steps before the first Load. On a schema update, also increase Register's version.
    public void RegisterMigration<T>(int fromVersion, Func<JObject, JObject> migration) where T : SaveData
    {
        if (migration == null) throw new ArgumentNullException(nameof(migration));
        lock (m_ioLock)
        {
            var schema = Schema<T>();
            if (fromVersion < 1 || fromVersion >= schema.Version) throw new ArgumentOutOfRangeException(nameof(fromVersion));
            schema.Migrations.Add(fromVersion, migration);
        }
    }

    private FileSchema Schema<T>() where T : SaveData => m_schemas[typeof(T)];
    private string FilePath<T>() where T : SaveData => Path.Combine(RootPath, Schema<T>().Name);

    // Only a missing file means no save. Invalid JSON, invalid version and IO errors propagate.
    public T Load<T>() where T : SaveData
    {
        lock (m_ioLock)
        {
            var schema = Schema<T>();
            string path = FilePath<T>();
            JObject root = ReadOrNull(path);
            if (root == null) return null;
            int version = ReadVersion(root);
            if (version > schema.Version)
                throw new InvalidDataException($"{schema.Name}: newer save version {version}.");
            int originalVersion = version;
            bool migrated = version < schema.Version;
            while (version < schema.Version)
            {
                if (!schema.Migrations.TryGetValue(version, out var migration))
                    throw new InvalidDataException($"{schema.Name}: missing migration {version} -> {version + 1}.");
                root = migration(root) ?? throw new InvalidDataException("Migration returned null.");
                root["SaveVersion"] = ++version;
            }
            var data = Deserialize<T>(root);
            if (migrated)
            {
                // Keep a pre-migration copy separate from the rolling backup.
                string migrationBackup = path + ".v" + originalVersion + "." + Guid.NewGuid().ToString("N") + ".bak";
                File.Copy(path, migrationBackup);
                WriteData(path, schema, data); // Only after all steps and validation succeed.
            }
            return data;
        }
    }

    public void Save<T>(T data) where T : SaveData
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        lock (m_ioLock)
        {
            var schema = Schema<T>();
            string path = FilePath<T>();
            JObject existing = ReadOrNull(path);
            if (existing != null)
            {
                if (ReadVersion(existing) != schema.Version)
                    throw new InvalidDataException($"{schema.Name}: load/migrate existing save before overwriting.");
                Deserialize<T>(existing); // Do not silently overwrite a malformed existing file.
            }
            if (data.SaveVersion != schema.Version)
                throw new InvalidDataException($"{schema.Name}: wrong in-memory save version.");
            WriteData(path, schema, data);
        }
    }

    // Only use when a run is explicitly finished or abandoned. Not called on application quit.
    public void DeleteRun<T>() where T : RunSaveData
    {
        lock (m_ioLock)
        {
            string path = FilePath<T>();
            var existing = ReadOrNull(path);
            if (existing == null) return;
            if (ReadVersion(existing) != Schema<T>().Version)
                throw new InvalidDataException("Refusing to delete a mismatched save version.");
            Deserialize<T>(existing);
            File.Delete(path);
        }
    }

    private static JObject ReadOrNull(string path)
    {
        try
        {
            return JObject.Parse(File.ReadAllText(path, Encoding.UTF8), new JsonLoadSettings
            { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        }
        catch (FileNotFoundException) { return null; }
    }

    private static int ReadVersion(JObject root)
    {
        JToken token = root["SaveVersion"];
        if (token == null || token.Type != JTokenType.Integer)
            throw new InvalidDataException("Missing or invalid SaveVersion.");
        int version = token.Value<int>();
        if (version < 1) throw new InvalidDataException("Invalid SaveVersion.");
        return version;
    }

    private static JsonSerializer NewSerializer() => JsonSerializer.Create(new JsonSerializerSettings
    {
        TypeNameHandling = TypeNameHandling.None,
        DateParseHandling = DateParseHandling.None,
        MetadataPropertyHandling = MetadataPropertyHandling.Ignore,

        Converters =
        {
            new NodeSaveDataConverter()
        }
    });

    private static T Deserialize<T>(JObject root) where T : SaveData
    {
        T data = root.ToObject<T>(NewSerializer());
        if (data == null) throw new InvalidDataException("Empty save object.");
        data.Validate();
        return data;
    }

    private void WriteData<T>(string path, FileSchema schema, T data) where T : SaveData
    {
        data.Validate();
        var root = JObject.FromObject(data, NewSerializer());
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        root["SaveVersion"] = schema.Version;
        root["GameVersion"] = m_gameVersion;
        root["LastSaveTime"] = now;
        Deserialize<T>(root);

        // Same-volume replacement. *.tmp and *.bak are excluded from Auto-Cloud.
        // If replacement is unsupported or fails, fail without a delete-then-move fallback.
        string temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(root.ToString(Formatting.Indented));
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);

        data.SaveVersion = schema.Version;
        data.GameVersion = m_gameVersion;
        data.LastSaveTime = now;
    }
}
