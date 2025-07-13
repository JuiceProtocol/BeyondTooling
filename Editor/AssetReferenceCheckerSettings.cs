using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JuiceProtocol.BeyondTooling
{
	[FilePath( "JuiceProtocol/BeyondTooling/AssetReferenceCheckerSettings.foo", FilePathAttribute.Location.PreferencesFolder )]
	internal class AssetReferenceCheckerSettings : ScriptableSingleton<AssetReferenceCheckerSettings>
	{
		private static readonly List<string> DefaultFileExtensions = new() { ".prefab", ".asset", ".unity", };
		private static readonly List<string> DefaultPathsToSearch = new() { "Assets/", };

		[SerializeField]
		private List<string> _fileExtensions = new( DefaultFileExtensions );
		[SerializeField]
		private List<string> _pathsToSearch = new( DefaultPathsToSearch );

		public List<string> FileExtensions => _fileExtensions;
		public List<string> PathsToSearch => _pathsToSearch;

		public bool SearchAllFileExtensions => FileExtensions.Count == 0;
		public bool SearchAllPaths => PathsToSearch.Count == 0;

		public void SaveSettings()
		{
			Save( true );
		}

		public void RestoreDefaults()
		{
			_fileExtensions = new List<string>( DefaultFileExtensions );
			_pathsToSearch = new List<string>( DefaultPathsToSearch );
		}
	}
}