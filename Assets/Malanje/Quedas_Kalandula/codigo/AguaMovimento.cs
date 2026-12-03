using UnityEngine;

public class AguaMovimento : MonoBehaviour
{
    public float velocidade = 1.2f;
    private Material mat;

    void Start()
    {
        mat = GetComponent<SpriteRenderer>().material;
    }

    void Update()
    {
        float offset = Time.time * velocidade;
        mat.mainTextureOffset = new Vector2(0, offset);
    }
}