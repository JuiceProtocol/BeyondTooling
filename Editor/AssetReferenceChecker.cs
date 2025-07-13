using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace JuiceProtocol.BeyondTooling
{
	internal static class AssetReferenceChecker
	{
		private static readonly List<string> ValidPaths = new();
		private static readonly HashSet<string> Guids = new();

		private static double _lastProgressUpdateTime;

		private static bool _processing;
		private static float _progress;
		private static CancellationTokenSource _cancellationTokenSource;

		[MenuItem( "Assets/BeyondTooling/Find All References", false, 2000 )]
		private static void FindReferencesByGuid()
		{
			if( _processing )
				return;

			Object[] selected = Selection.objects.Where( x => x != null ).ToArray();

			GatherAssetPaths();
			Search( objects: selected, findAllReferences: true );
		}

		[MenuItem( "Assets/BeyondTooling/Check If Not Referenced", false, 2001 )]
		private static void CheckIfAnyReferenceExists()
		{
			if( _processing )
				return;

			Object[] selected = Selection.objects.Where( x => x != null ).ToArray();
			GatherAssetPaths();
			Search( objects: selected, findAllReferences: false );
		}

		private static void GatherAssetPaths()
		{
			string[] unfilteredPaths = AssetDatabase.GetAllAssetPaths();
			ValidPaths.Clear();
			foreach( string assetPath in unfilteredPaths )
			{
				if( assetPath.Contains( "AddressableAssetsData" ) )
					continue;

				if( !AssetReferenceCheckerSettings.instance.SearchAllPaths )
				{
					bool containsPath = false;
					foreach( string path in AssetReferenceCheckerSettings.instance.PathsToSearch )
					{
						if( !assetPath.StartsWith( path ) )
							continue;

						containsPath = true;
						break;
					}

					if( !containsPath )
						continue;
				}

				bool searchAllFileExtensions = AssetReferenceCheckerSettings.instance.SearchAllFileExtensions;
				bool validExtension =
					AssetReferenceCheckerSettings.instance.FileExtensions.Contains( Path.GetExtension( assetPath ) );
				if( searchAllFileExtensions || validExtension )
					ValidPaths.Add( assetPath );
			}
		}

		private static void Search( Object[] objects, bool findAllReferences )
		{
			_cancellationTokenSource = new CancellationTokenSource();

			Guids.Clear();
			foreach( Object obj in objects )
			{
				string assetPath = AssetDatabase.GetAssetPath( obj );
				string guid = AssetDatabase.AssetPathToGUID( assetPath );
				Guids.Add( guid );
			}

			_processing = true;
			EditorApplication.update += UpdateProgress;

			ThreadLocal<Dictionary<string, List<string>>> localMatches =
				new( () => new Dictionary<string, List<string>>(), true );

			int processed = 0;

			ConcurrentDictionary<string, byte> guidsToCheck = new();
			foreach( string guid in Guids )
				guidsToCheck.TryAdd( guid, 0 );

			Task.Run(
				() =>
				{
					Parallel.ForEach(
						Partitioner.Create( 0, ValidPaths.Count ),
						new ParallelOptions { CancellationToken = _cancellationTokenSource.Token },
						range =>
						{
							Dictionary<string, List<string>> localList = localMatches.Value;
							for( int i = range.Item1; i < range.Item2; i++ )
							{
								if( _cancellationTokenSource.IsCancellationRequested )
									return;

								if( guidsToCheck.Count == 0 )
									return;

								string path = ValidPaths[i];

								byte[] buffer = File.ReadAllBytes( path );
								foreach( string guid in guidsToCheck.Keys )
								{
									byte[] guidBytes = Encoding.UTF8.GetBytes( guid );
									if( ContainsGuidBytes( buffer, guidBytes ) )
									{
										lock( localList )
										{
											if( !localList.ContainsKey( guid ) )
												localList.Add( guid, new List<string> { path } );
											else
												localList[guid].Add( path );
										}

										if( !findAllReferences )
											guidsToCheck.TryRemove( guid, out _ );
									}
								}

								int current = Interlocked.Increment( ref processed );
								_progress = current / (float)ValidPaths.Count;
							}
						}
					);

					Dictionary<string, List<string>> combinedMatches = new();
					foreach( Dictionary<string, List<string>> localMatchesValue in localMatches.Values )
					{
						foreach( ( string guid, List<string> matches ) in localMatchesValue )
						{
							if( !combinedMatches.ContainsKey( guid ) )
								combinedMatches.Add( guid, new List<string>( matches ) );
							else
								combinedMatches[guid].AddRange( matches );
						}
					}

					EditorApplication.delayCall += () =>
					{
						_processing = false;
						AssetReferenceCheckerResultWindow.ShowWindow(
							combinedMatches,
							Guids,
							findNotReferenced: !findAllReferences
						);
						CleanUp();
					};
				},
				_cancellationTokenSource.Token
			);
		}

		private static bool ContainsGuidBytes( byte[] buffer, byte[] guidBytes )
		{
			for( int i = 0; i < buffer.Length - guidBytes.Length; i++ )
			{
				bool found = true;
				for( int j = 0; j < guidBytes.Length; j++ )
				{
					if( buffer[i + j] != guidBytes[j] )
					{
						found = false;
						break;
					}
				}
				if( found )
					return true;
			}
			return false;
		}

		private static void UpdateProgress()
		{
			double time = EditorApplication.timeSinceStartup;

			if( time - _lastProgressUpdateTime < 0.5 )
				return;

			_lastProgressUpdateTime = time;

			if( EditorUtility.DisplayCancelableProgressBar(
				   "AssetReferenceChecker",
				   $"Searching references for {Guids.Count} object(s) in {ValidPaths.Count} paths...",
				   _progress
			   ) )
			{
				_cancellationTokenSource.Cancel();
				CleanUp();
			}
		}

		private static void CleanUp()
		{
			EditorApplication.update -= UpdateProgress;
			EditorUtility.ClearProgressBar();
			_cancellationTokenSource.Dispose();
			_cancellationTokenSource = null;
			_processing = false;
			_progress = 0;
			_lastProgressUpdateTime = 0;

			Guids.Clear();
			ValidPaths.Clear();
		}
	}
}