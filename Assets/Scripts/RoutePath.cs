using UnityEngine;

public class RoutePath : MonoBehaviour
{
    public TeamGame.Maps.PixelMap mapSource;
    public Transform[] waypoints;
    void OnEnable(){ResolveLocalMap();}
    public void ResolveLocalMap()
    {
        if(mapSource && mapSource.gameObject.scene==gameObject.scene)return;
        foreach(var root in gameObject.scene.GetRootGameObjects())
        {
            var local=root.GetComponentInChildren<TeamGame.Maps.PixelMap>(true);
            if(local){mapSource=local;return;}
        }
        mapSource=null;
    }
    public Vector3[] Points
    {
        get
        {
            if(!mapSource || mapSource.gameObject.scene!=gameObject.scene)ResolveLocalMap();
            if(mapSource != null)
            {
                var sourcePoints=new Vector3[mapSource.Route.Count];
                for(int i=0;i<sourcePoints.Length;i++)sourcePoints[i]=mapSource.Route[i];
                return sourcePoints;
            }
            if(waypoints==null)return System.Array.Empty<Vector3>();
            var result = new Vector3[waypoints.Length];
            for (int i = 0; i < result.Length; i++) result[i] = waypoints[i].position;
            return result;
        }
    }
    void OnDrawGizmos()
    {
        if(mapSource != null)
        {
            var points=Points;Gizmos.color=new Color(.4f,1,.8f);
            for(int i=0;i<points.Length;i++)
            {
                Gizmos.DrawWireSphere(points[i],.12f);
                if(i>0)Gizmos.DrawLine(points[i-1],points[i]);
            }
            return;
        }
        if (waypoints == null) return;
        Gizmos.color = new Color(.4f, 1, .8f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (!waypoints[i]) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, .12f);
            if (i > 0 && waypoints[i-1]) Gizmos.DrawLine(waypoints[i-1].position, waypoints[i].position);
        }
    }
}
