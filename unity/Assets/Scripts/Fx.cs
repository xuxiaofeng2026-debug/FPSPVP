using UnityEngine;

// 弹道 / 命中特效
public static class Fx
{
    static Material _line;
    static Material _spark;

    static Material LineMat
    {
        get
        {
            if (_line == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Unlit/Color");
                _line = new Material(sh);
            }
            return _line;
        }
    }

    static Material SparkMat
    {
        get
        {
            if (_spark == null)
            {
                var sh = Shader.Find("Unlit/Color");
                if (sh == null) sh = Shader.Find("Standard");
                _spark = new Material(sh);
                _spark.color = new Color(1f, 0.85f, 0.45f);
            }
            return _spark;
        }
    }

    public static void Tracer(Vector3 a, Vector3 b, Color c)
    {
        var go = new GameObject("tracer");
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.startWidth = 0.06f;
        lr.endWidth = 0.02f;
        lr.useWorldSpace = true;
        lr.material = LineMat;
        lr.startColor = c;
        lr.endColor = new Color(c.r, c.g, c.b, 0.05f);
        var life = go.AddComponent<FxLife>();
        life.life = 0.055f;
    }

    public static void Impact(Vector3 p, Vector3 n)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "spark";
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.transform.position = p + n * 0.03f;
        go.transform.localScale = Vector3.one * Random.Range(0.05f, 0.11f);
        go.transform.rotation = Quaternion.LookRotation(n);
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = SparkMat;
        var life = go.AddComponent<FxLife>();
        life.life = 0.09f;
    }
}

public class FxLife : MonoBehaviour
{
    public float life = 0.1f;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        if (t >= life) Object.Destroy(gameObject);
    }
}
