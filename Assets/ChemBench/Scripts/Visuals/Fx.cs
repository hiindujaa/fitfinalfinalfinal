using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Falling drops and rising bubbles. Put on an "Effects" object and drag in a small Drop prefab and Bubble prefab
    /// (e.g. tiny spheres with an Unlit material). Copies are reused, not destroyed.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public GameObject dropPrefab;
        public GameObject bubblePrefab;
        public int maxBubbles = 150;

        class Particle
        {
            public GameObject go;
            public Renderer renderer;
            public bool isDrop;
            public Vector3 velocity;
            public float endY;
            public float life;
            public Vector3 baseScale;
        }

        static Fx instance;
        readonly List<Particle> live = new List<Particle>();
        readonly Stack<Particle> dropPool = new Stack<Particle>();
        readonly Stack<Particle> bubblePool = new Stack<Particle>();
        MaterialPropertyBlock mpb;
        int bubbleCount;

        void Awake()
        {
            instance = this;
            mpb = new MaterialPropertyBlock();
        }

        public static void Drop(Vector3 from, float endY, Color colour)
        {
            if (instance == null || instance.dropPrefab == null) return;
            var p = instance.Get(true);
            p.go.transform.position = from;
            p.velocity = Vector3.zero;
            p.endY = endY;
            p.life = 3f;
            instance.mpb.SetColor(ChemMaterials.ColorId, colour);
            p.renderer.SetPropertyBlock(instance.mpb);
        }

        public static void Bubble(Vector3 from, float surfaceY)
        {
            if (instance == null || instance.bubblePrefab == null || instance.bubbleCount >= instance.maxBubbles) return;
            var p = instance.Get(false);
            p.go.transform.position = from;
            p.velocity = new Vector3(0, Random.Range(0.03f, 0.06f), 0);
            p.endY = surfaceY;
            p.life = 4f;
        }

        Particle Get(bool drop)
        {
            var pool = drop ? dropPool : bubblePool;
            Particle p = pool.Count > 0 ? pool.Pop() : null;
            if (p == null)
            {
                var go = Instantiate(drop ? dropPrefab : bubblePrefab, transform);
                p = new Particle { go = go, renderer = go.GetComponentInChildren<Renderer>(), isDrop = drop, baseScale = go.transform.localScale };
            }
            p.go.transform.localScale = p.baseScale * ChemBenchApp.S;
            p.go.SetActive(true);
            live.Add(p);
            if (!drop) bubbleCount++;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.isDrop) p.velocity += Physics.gravity * dt;
                p.go.transform.position += p.velocity * dt;
                float y = p.go.transform.position.y;
                bool done = p.life <= 0 || (p.isDrop ? y <= p.endY : y >= p.endY);
                if (!done) continue;
                p.go.SetActive(false);
                live.RemoveAt(i);
                if (p.isDrop) dropPool.Push(p);
                else { bubblePool.Push(p); bubbleCount--; }
            }
        }
    }
}
