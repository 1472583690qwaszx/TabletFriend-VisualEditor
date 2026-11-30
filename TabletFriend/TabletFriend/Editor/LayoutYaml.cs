using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TabletFriend.Data;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace TabletFriend.Editor
{
	/// <summary>
	/// Reads and writes the original TabletFriend YAML format. The visual editor
	/// uses this class so users never have to edit YAML themselves.
	/// </summary>
	public static class LayoutYaml
	{
		private static readonly IDeserializer Deserializer = new DeserializerBuilder()
			.WithNamingConvention(UnderscoredNamingConvention.Instance)
			.IgnoreUnmatchedProperties()
			.Build();

		private static readonly ISerializer Serializer = new SerializerBuilder()
			.WithNamingConvention(UnderscoredNamingConvention.Instance)
			.ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull | DefaultValuesHandling.OmitDefaults)
			.Build();

		public static LayoutData Deserialize(string yaml)
		{
			if (string.IsNullOrWhiteSpace(yaml))
			{
				throw new FormatException("布局文件为空。");
			}

			var data = Deserializer.Deserialize<LayoutData>(yaml.Replace("\t", "  "));
			if (data == null)
			{
				throw new FormatException("无法读取布局。");
			}
			data.Buttons ??= new Dictionary<string, ButtonData>();
			return data;
		}

		public static string Serialize(LayoutData data)
		{
			if (data == null)
			{
				throw new ArgumentNullException(nameof(data));
			}

			data.Buttons ??= new Dictionary<string, ButtonData>();
			foreach (var button in data.Buttons)
			{
				if (string.IsNullOrWhiteSpace(button.Key))
				{
					throw new FormatException("按钮内部名称不能为空。");
				}
				if (button.Value == null)
				{
					throw new FormatException("按钮 '" + button.Key + "' 没有配置内容。");
				}
			}

			var builder = new StringBuilder();
			using (var writer = new StringWriter(builder))
			{
				Serializer.Serialize(writer, data);
			}
			return builder.ToString();
		}

		public static LayoutData Load(string path)
		{
			return Deserialize(File.ReadAllText(path));
		}

		public static void Save(string path, LayoutData data)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				throw new ArgumentException("保存路径不能为空。", nameof(path));
			}

			var fullPath = Path.GetFullPath(path);
			var directory = Path.GetDirectoryName(fullPath);
			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}

			var yaml = Serialize(data);
			var temporaryPath = fullPath + ".editor-tmp";
			File.WriteAllText(temporaryPath, yaml, new UTF8Encoding(false));

			try
			{
				if (File.Exists(fullPath))
				{
					File.Copy(fullPath, fullPath + ".bak", true);
					File.Replace(temporaryPath, fullPath, null);
				}
				else
				{
					File.Move(temporaryPath, fullPath);
				}
			}
			finally
			{
				if (File.Exists(temporaryPath))
				{
					File.Delete(temporaryPath);
				}
			}
		}
	}
}
