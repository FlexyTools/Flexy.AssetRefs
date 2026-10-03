using System.Collections;
using System.Linq;
using System.Reflection;

namespace Flexy.AssetRefs.Pipelines;

public interface IAssetRefsSource	
{
	public	List<AssetRef>	CollectAssets( ); 
}

public static class		RefsCollector		 
{
	public static	List<Object>	CollectObjectsDeep	( System.Object obj, params String[]? ignoreFields )	
	{
		var refs = CollectRefsDeep(obj, ignoreFields);
		return refs.Select(AssetLoader.EditorLoadAssetRaw).Where(o => o != null).ToList()!;
	}
	public static	List<AssetRef>	CollectRefsDeep		( System.Object obj, params String[]? ignoreFields )	
	{
		var result = new List<AssetRef>();
		CollectRefsDeep( obj, ignoreFields, new HashSet<Object>(), result );
		return result;
	}
	private static	void			CollectRefsDeep		( System.Object obj, String[]? ignoreFields, HashSet<Object> visited, List<AssetRef> result )	
	{
		if (obj is Object unityObj && !visited.Add(unityObj))
			return;
		
		var type	= obj.GetType();
			
		var fields	= new List<FieldInfo>();

		do
		{
			fields.AddRange( type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).ToList( ) );
			type = type.BaseType;
		}
		while ( type != null && type != typeof(ScriptableObject) && type != typeof(MonoBehaviour) );
			
		// DistinctBy
		{
			var uniqueNames = new HashSet<String>( );
			fields = fields.Where( f => uniqueNames.Add(f.Name) ).ToList( );
		}
			
		fields = fields.Where( f => f.FieldType is { IsEnum: false, IsPrimitive: false } && f.FieldType != typeof(String) ).ToList( );
		fields = fields.Where( f => f.IsPublic || f.GetCustomAttribute<SerializeField>(true) != null || f.GetCustomAttribute<SerializeReference>(true) != null ).ToList( ); 
			
		if( ignoreFields != null )
			fields = fields.Where( f => !ignoreFields.Contains( f.Name ) ).ToList( );
			
		foreach (var field in fields)
		{
			var fieldObj = field.GetValue( obj );

			if (fieldObj == null)
				continue;
				
			if (fieldObj is IRefLike r1)
			{
				var asset = new AssetRef( r1.Uid, r1.SubId );
				result.Add( asset );
			}
			else if (fieldObj is IEnumerable enumerable)
			{
				foreach (var e in enumerable)
				{
					if (e == null)
						continue;
					
					var eType = e.GetType( );
					
					if (eType.IsPrimitive | eType == typeof(String))
						continue;
						
					if (e is IRefLike r2)
					{
						var asset = new AssetRef( r2.Uid, r2.SubId );
						result.Add( asset );
					}
					else
					{
						CollectRefsDeep( e, null, visited, result );
					}
				}
			}
			else
			{
				CollectRefsDeep( fieldObj, null, visited, result );
			}
		}
	}
}