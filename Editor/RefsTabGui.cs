using UnityEditor.UIElements;

namespace Flexy.AssetRefs.Editor;

public static class RefsTabGui
{
	private const	Int32	ItemHeight	= 16;
	private const	Int32	MaxHeight	= 800;
	private const	String	TreeModeKey	= "Flexy.AssetRefs.RefsTab.TreeMode";

	public static	VisualElement	Create			( String name, IEnumerable<String> assetPaths )	
	{
		var allPaths	= assetPaths.OrderBy( p => p ).ToList( );
		var shownPaths	= new List<String>( allPaths );
		var searchKey	= $"Flexy.AssetRefs.RefsTab.Search.{name}";

		var root		= new VisualElement { name = name };
		var toolbar		= new Toolbar( );
		var search		= new ToolbarSearchField { style = { flexGrow = 1, flexShrink = 1, width = StyleKeyword.Auto } };
		var listToggle	= new ToolbarToggle { text = "List" };
		var treeToggle	= new ToolbarToggle { text = "Tree" };
		var countLabel	= new Label( ) { style = { marginTop = 2, marginBottom = 2 } };
		var listView	= new ListView( shownPaths, ItemHeight, MakeRow, BindListRow ) { selectionType = SelectionType.Single, style = { maxHeight = MaxHeight } };
		var treeView	= new TreeView { fixedItemHeight = ItemHeight, selectionType = SelectionType.Single, style = { maxHeight = MaxHeight } };

		treeView.makeItem = MakeRow;
		treeView.bindItem = BindTreeRow;

		search.SetValueWithoutNotify( SessionState.GetString( searchKey, "" ) );

		toolbar.Add( search );
		toolbar.Add( listToggle );
		toolbar.Add( treeToggle );
		root.Add( toolbar );
		root.Add( countLabel );
		root.Add( listView );
		root.Add( treeView );

		search.RegisterValueChangedCallback( e =>
		{
			SessionState.SetString( searchKey, e.newValue );
			ApplyFilter( );
		} );
		listToggle.RegisterValueChangedCallback( _ => SetTreeMode( false ) );
		treeToggle.RegisterValueChangedCallback( _ => SetTreeMode( true ) );
		listView.selectedIndicesChanged += indices => PingAsset( indices.Select( i => shownPaths[i] ) );
		treeView.selectedIndicesChanged += indices => PingAsset( indices.Select( i => treeView.GetItemDataForIndex<Node>( i ).Path ) );

		ApplyFilter( );
		SetTreeMode( EditorPrefs.GetBool( TreeModeKey, false ) );

		return root;

		void ApplyFilter( )
		{
			var tokens = search.value.Split( ' ', StringSplitOptions.RemoveEmptyEntries );

			shownPaths.Clear( );
			shownPaths.AddRange( allPaths.Where( p => tokens.All( t => p.Contains( t, StringComparison.OrdinalIgnoreCase ) ) ) );

			countLabel.text = tokens.Length == 0 ? $"Count: {allPaths.Count}" : $"Count: {shownPaths.Count} / {allPaths.Count}";

			listView.Rebuild( );
			treeView.SetRootItems( BuildTree( shownPaths ) );
			treeView.Rebuild( );

			if( tokens.Length == 0 )
				treeView.ExpandRootItems( );
			else
				treeView.ExpandAll( );
		}

		void SetTreeMode( Boolean isTree )
		{
			EditorPrefs.SetBool( TreeModeKey, isTree );
			listToggle.SetValueWithoutNotify( !isTree );
			treeToggle.SetValueWithoutNotify( isTree );
			listView.style.display = isTree ? DisplayStyle.None : DisplayStyle.Flex;
			treeView.style.display = isTree ? DisplayStyle.Flex : DisplayStyle.None;
		}

		void BindListRow( VisualElement row, Int32 index )
		{
			var path = shownPaths[index];

			BindRow( row, path, Path.GetFileName( path ), Path.GetDirectoryName( path ) );
		}

		void BindTreeRow( VisualElement row, Int32 index )
		{
			var node = treeView.GetItemDataForIndex<Node>( index );

			BindRow( row, node.Path, node.Name, node.IsFolder ? $"({node.Count})" : "" );
		}
	}

	private static	VisualElement	MakeRow			( )	
	{
		var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
		row.Add( new Image { style = { width = 16, height = 16, flexShrink = 0, marginRight = 2 } } );
		row.Add( new Label { style = { minWidth = 300 } } );
		row.Add( new Label { style = { color = new Color( 0.6f, 0.6f, 0.6f ) } } );
		return row;
	}
	private static	void			BindRow			( VisualElement row, String path, String name, String details )	
	{
		(row.hierarchy[0] as Image)!.image	= AssetDatabase.GetCachedIcon( path );
		(row.hierarchy[1] as Label)!.text	= name;
		(row.hierarchy[2] as Label)!.text	= details;
		row.tooltip							= path;
	}
	private static	void			PingAsset		( IEnumerable<String> paths )	
	{
		var path = paths.FirstOrDefault( );
		if( String.IsNullOrEmpty( path ) )
			return;

		EditorGUIUtility.PingObject( AssetDatabase.LoadMainAssetAtPath( path ) );
	}
	private static	List<TreeViewItemData<Node>>	BuildTree	( List<String> paths )	
	{
		var rootFolder = new Folder( );

		foreach( var path in paths )
		{
			var parts	= path.Split( '/' );
			var folder	= rootFolder;

			for( var i = 0; i < parts.Length - 1; i++ )
			{
				if( !folder.Folders.TryGetValue( parts[i], out var subFolder ) )
					folder.Folders[parts[i]] = subFolder = new( );

				folder = subFolder;
				folder.Count++;
			}

			folder.Files.Add( path );
		}

		var nextId = 0;

		return ToItems( rootFolder, "" );

		List<TreeViewItemData<Node>> ToItems( Folder folder, String folderPath )
		{
			var items = new List<TreeViewItemData<Node>>( );

			foreach( var (folderName, subFolder) in folder.Folders )
			{
				var subPath = folderPath.Length == 0 ? folderName : $"{folderPath}/{folderName}";
				items.Add( new( nextId++, new( folderName, subPath, true, subFolder.Count ), ToItems( subFolder, subPath ) ) );
			}

			foreach( var file in folder.Files )
				items.Add( new( nextId++, new( Path.GetFileName( file ), file, false, 0 ) ) );

			return items;
		}
	}

	private sealed class Folder
	{
		public readonly	SortedDictionary<String, Folder>	Folders	= new( StringComparer.Ordinal );
		public readonly	List<String>						Files	= new( );
		public			Int32								Count;
	}

	private readonly struct Node
	{
		public Node( String name, String path, Boolean isFolder, Int32 count )
		{
			Name		= name;
			Path		= path;
			IsFolder	= isFolder;
			Count		= count;
		}

		public readonly	String	Name;
		public readonly	String	Path;
		public readonly	Boolean	IsFolder;
		public readonly	Int32	Count;
	}
}
