using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CaminhosDeAngola.Interface
{
    public enum VarianteBotao
    {
        Terra,      // terracota: accao principal
        Asfalto,    // azul do asfalto: accao secundaria
        Inactivo    // cinzento: sem saldo / indisponivel
    }

    /// <summary>
    /// Estilo visual dos menus (pixel art, paleta de Luanda: telhados de
    /// terracota, creme das torres, asfalto azulado e risca amarela).
    /// Os sprites e as fontes estao em Assets/Resources/UI. Cada pixel de arte
    /// ocupa 4 unidades do canvas (os sprites usam PPU 25 com canvas a 100).
    /// Tamanhos de letra aconselhados: Silkscreen 16/24/32, Press Start 2P 24/40.
    /// </summary>
    public static class TemaPixel
    {
        // ---- Cores tiradas das artes do jogo ----
        public static readonly Color Contorno = new Color32(31, 27, 22, 255);
        public static readonly Color Creme = new Color32(243, 230, 196, 255);
        public static readonly Color Amarelo = new Color32(240, 192, 72, 255);
        public static readonly Color Terracota = new Color32(232, 150, 60, 255);
        public static readonly Color TerracotaEscura = new Color32(236, 100, 84, 255);
        public static readonly Color Castanho = new Color32(170, 158, 130, 255);
        public static readonly Color VerdeEscuro = new Color32(110, 205, 130, 255);
        public static readonly Color VerdeClaro = new Color32(150, 200, 130, 255);
        public static readonly Color VermelhoClaro = new Color32(230, 96, 80, 255);
        public static readonly Color FundoEcra = new Color32(12, 10, 18, 215);

        private static Font fonteTitulo;
        private static Font fonteCorpo;

        /// <summary>Press Start 2P: titulos e precos.</summary>
        public static Font FonteTitulo
        {
            get
            {
                if (fonteTitulo == null) fonteTitulo = CarregarFonte("UI/Fontes/PressStart2P-Regular");
                return fonteTitulo;
            }
        }

        /// <summary>Silkscreen: texto corrido.</summary>
        public static Font FonteCorpo
        {
            get
            {
                if (fonteCorpo == null) fonteCorpo = CarregarFonte("UI/Fontes/Silkscreen-Regular");
                return fonteCorpo;
            }
        }

        private static Font CarregarFonte(string caminho)
        {
            Font fonte = Resources.Load<Font>(caminho);
            return fonte != null ? fonte : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Sprite Sprite(string nome)
        {
            return Resources.Load<Sprite>("UI/" + nome);
        }

        // ---------------------------------------------------------------
        // Bandeira de Angola (desenhada em codigo, para o ecra final)
        // ---------------------------------------------------------------

        private static Sprite spriteBandeira;

        /// <summary>Bandeira de Angola em pixel art (3:2), gerada uma vez e reutilizada.</summary>
        public static Sprite SpriteBandeiraAngola()
        {
            if (spriteBandeira != null) return spriteBandeira;

            const int largura = 120;
            const int altura = 80;
            Color32[] pixels = new Color32[largura * altura];

            Color32 vermelho = new Color32(204, 9, 47, 255);
            Color32 preto = new Color32(13, 12, 12, 255);
            Color32 amarelo = new Color32(255, 203, 0, 255);
            Color32 contorno = new Color32(31, 27, 22, 255);

            // Duas faixas horizontais: vermelho em cima, preto em baixo.
            for (int y = 0; y < altura; y++)
                for (int x = 0; x < largura; x++)
                    pixels[y * largura + x] = y >= altura / 2 ? vermelho : preto;

            float cx = largura / 2f;
            float cy = altura / 2f;

            for (int y = 0; y < altura; y++)
            {
                for (int x = 0; x < largura; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = px - cx;
                    float dy = py - cy;
                    float raio = Mathf.Sqrt(dx * dx + dy * dy);
                    bool pintar = false;

                    // Meia roda dentada (arco superior com dentes).
                    if (dy >= 0f && raio >= 19f && raio <= 24f)
                        pintar = true;
                    if (dy >= 0f && raio > 24f && raio <= 28.5f)
                    {
                        float angulo = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        for (int d = 0; d < 6; d++)
                        {
                            float centroDente = 20f + d * 28f;
                            if (Mathf.Abs(angulo - centroDente) <= 5.5f)
                            {
                                pintar = true;
                                break;
                            }
                        }
                    }

                    // Estrela de cinco pontas ao centro.
                    if (!pintar && DentroEstrela(px, py, cx, cy + 1.5f, 12.5f, 5f))
                        pintar = true;

                    // Catana na diagonal, por baixo da estrela.
                    if (!pintar && DistanciaSegmento(px, py, cx - 21f, cy - 11f, cx + 19f, cy - 5f) <= 2.4f)
                        pintar = true;
                    if (!pintar && DistanciaSegmento(px, py, cx + 19f, cy - 5f, cx + 26f, cy - 9f) <= 3.1f)
                        pintar = true;

                    if (pintar) pixels[y * largura + x] = amarelo;
                }
            }

            // Contorno escuro, como nos restantes sprites do jogo.
            for (int y = 0; y < altura; y++)
                for (int x = 0; x < largura; x++)
                    if (x < 2 || x >= largura - 2 || y < 2 || y >= altura - 2)
                        pixels[y * largura + x] = contorno;

            Texture2D textura = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
            textura.name = "ui_bandeira_angola";
            textura.filterMode = FilterMode.Point;
            textura.wrapMode = TextureWrapMode.Clamp;
            textura.SetPixels32(pixels);
            textura.Apply();

            spriteBandeira = UnityEngine.Sprite.Create(textura, new Rect(0f, 0f, largura, altura), new Vector2(0.5f, 0.5f), 100f);
            spriteBandeira.name = "ui_bandeira_angola";
            return spriteBandeira;
        }

        /// <summary>Bandeira de Angola centrada numa linha do painel (3:2).</summary>
        public static RectTransform CriarBandeiraAngola(Transform pai, float largura = 240f, float altura = 160f)
        {
            RectTransform linha = Novo("BandeiraAngola", pai);
            LayoutElement le = linha.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = altura + 16f;
            le.minHeight = altura + 16f;

            RectTransform bandeira = Novo("Bandeira", linha);
            bandeira.anchorMin = bandeira.anchorMax = new Vector2(0.5f, 0.5f);
            bandeira.pivot = new Vector2(0.5f, 0.5f);
            bandeira.anchoredPosition = Vector2.zero;
            bandeira.sizeDelta = new Vector2(largura, altura);

            Image imagem = bandeira.gameObject.AddComponent<Image>();
            imagem.sprite = SpriteBandeiraAngola();
            imagem.type = Image.Type.Simple;
            imagem.preserveAspect = true;
            imagem.raycastTarget = false;

            Outline contorno = bandeira.gameObject.AddComponent<Outline>();
            contorno.effectColor = Contorno;
            contorno.effectDistance = new Vector2(3f, -3f);
            contorno.useGraphicAlpha = false;
            return linha;
        }

        private static bool DentroEstrela(float px, float py, float cx, float cy, float raioExterior, float raioInterior)
        {
            Vector2 ponto = new Vector2(px, py);
            Vector2[] vertices = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angulo = (90f + i * 36f) * Mathf.Deg2Rad;
                float raio = (i % 2 == 0) ? raioExterior : raioInterior;
                vertices[i] = new Vector2(cx + Mathf.Cos(angulo) * raio, cy + Mathf.Sin(angulo) * raio);
            }

            bool dentro = false;
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                if ((vertices[i].y > ponto.y) != (vertices[j].y > ponto.y) &&
                    ponto.x < (vertices[j].x - vertices[i].x) * (ponto.y - vertices[i].y) /
                    (vertices[j].y - vertices[i].y) + vertices[i].x)
                    dentro = !dentro;
            }
            return dentro;
        }

        private static float DistanciaSegmento(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax;
            float aby = by - ay;
            float t = ((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby);
            t = Mathf.Clamp01(t);
            float qx = ax + abx * t;
            float qy = ay + aby * t;
            return Mathf.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
        }

        // ---------------------------------------------------------------
        // Utilitarios de RectTransform
        // ---------------------------------------------------------------

        public static RectTransform Novo(string nome, Transform pai)
        {
            GameObject go = new GameObject(nome, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(pai, false);
            return rt;
        }

        public static void Esticar(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Aplica um sprite em pixel art a uma imagem (esticado pelas margens, sem deformar).</summary>
        public static Image AplicarSprite(Image imagem, string nome, bool ladrilhar = true)
        {
            imagem.sprite = Sprite(nome);
            imagem.type = ladrilhar ? Image.Type.Tiled : Image.Type.Simple;
            imagem.color = Color.white;
            return imagem;
        }

        // ---------------------------------------------------------------
        // Pecas
        // ---------------------------------------------------------------

        /// <summary>Fundo escuro que cobre o ecra e bloqueia cliques no jogo.</summary>
        public static RectTransform CriarFundoEcra(Transform pai, string nome)
        {
            RectTransform rt = Novo(nome, pai);
            Esticar(rt);
            Image imagem = rt.gameObject.AddComponent<Image>();
            imagem.color = FundoEcra;
            return rt;
        }

        /// <summary>Caixa creme com moldura de terracota, ao centro do ecra, que cresce com o conteudo.</summary>
        public static RectTransform CriarPainel(Transform pai, float largura, bool comFaixa)
        {
            RectTransform caixa = Novo("Caixa", pai);
            caixa.anchorMin = caixa.anchorMax = new Vector2(0.5f, 0.5f);
            caixa.pivot = new Vector2(0.5f, 0.5f);
            caixa.anchoredPosition = Vector2.zero;
            caixa.sizeDelta = new Vector2(largura, 100f);
            AplicarSprite(caixa.gameObject.AddComponent<Image>(), "ui_painel");

            VerticalLayoutGroup vertical = caixa.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(44, 44, comFaixa ? 84 : 44, 44);
            vertical.spacing = 12f;
            vertical.childAlignment = TextAnchor.UpperCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            ContentSizeFitter ajuste = caixa.gameObject.AddComponent<ContentSizeFitter>();
            ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return caixa;
        }

        /// <summary>Faixa de telhado com o titulo, a meio do bordo de cima da caixa.</summary>
        public static void CriarFaixa(RectTransform caixa, string titulo, Color cor)
        {
            // Largura = 96 (tampas) + multiplo de 64 (o padrao de telhas repete-se a cada 64), para o desenho emendar.
            float desejada = Mathf.Max(520f, titulo.Length * 40f + 144f);
            float largura = 96f + 64f * Mathf.Ceil((desejada - 96f) / 64f);

            RectTransform faixa = Novo("Faixa", caixa);
            faixa.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            faixa.anchorMin = faixa.anchorMax = new Vector2(0.5f, 1f);
            faixa.pivot = new Vector2(0.5f, 0.5f);
            faixa.anchoredPosition = Vector2.zero;
            faixa.sizeDelta = new Vector2(largura, 96f);
            AplicarSprite(faixa.gameObject.AddComponent<Image>(), "ui_faixa");

            RectTransform rTexto = Novo("Titulo", faixa);
            Esticar(rTexto);
            Text texto = rTexto.gameObject.AddComponent<Text>();
            Configurar(texto, titulo, FonteTitulo, 40, cor, TextAnchor.MiddleCenter);
            texto.horizontalOverflow = HorizontalWrapMode.Overflow;
            AdicionarSombra(texto, 6f);

            faixa.SetAsLastSibling();
        }

        /// <summary>Troco de estrada com risca amarela, para separar blocos.</summary>
        public static RectTransform CriarDivisor(Transform pai)
        {
            RectTransform rt = Novo("Divisor", pai);
            AplicarSprite(rt.gameObject.AddComponent<Image>(), "ui_divisor");
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            return rt;
        }

        /// <summary>Placa escura (asfalto) para resumos. Os filhos sao dispostos na vertical.</summary>
        public static RectTransform CriarPlaca(Transform pai, string nome, string sprite = "ui_placa_escura")
        {
            RectTransform rt = Novo(nome, pai);
            AplicarSprite(rt.gameObject.AddComponent<Image>(), sprite);

            VerticalLayoutGroup vertical = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(24, 24, 20, 20);
            vertical.spacing = 8f;
            vertical.childAlignment = TextAnchor.MiddleCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Texto que cresce em altura conforme o conteudo (parte linhas se for preciso).</summary>
        public static Text CriarTexto(string nome, Transform pai, string conteudo, int tamanho, Color cor,
            bool titulo = false, TextAnchor alinhamento = TextAnchor.MiddleCenter, bool sombra = false)
        {
            RectTransform rt = Novo(nome, pai);
            Text texto = rt.gameObject.AddComponent<Text>();
            Configurar(texto, conteudo, titulo ? FonteTitulo : FonteCorpo, tamanho, cor, alinhamento);
            if (sombra) AdicionarSombra(texto, 4f);
            return texto;
        }

        /// <summary>Botao em pixel art. A altura normal e 96 (24 pixels de arte).</summary>
        public static Button CriarBotao(Transform pai, string rotulo, VarianteBotao variante, UnityAction accao, float altura = 96f)
        {
            RectTransform rt = Novo("Botao", pai);
            Image fundo = AplicarSprite(rt.gameObject.AddComponent<Image>(), "ui_botao_terra");

            Button botao = rt.gameObject.AddComponent<Button>();
            botao.targetGraphic = fundo;
            botao.transition = Selectable.Transition.SpriteSwap;
            DefinirVariante(botao, variante);
            if (accao != null) botao.onClick.AddListener(accao);

            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = altura;
            le.minHeight = altura;

            RectTransform rTexto = Novo("Rotulo", rt);
            Esticar(rTexto);
            Text texto = rTexto.gameObject.AddComponent<Text>();
            Configurar(texto, rotulo, FonteCorpo, 24, Creme, TextAnchor.MiddleCenter);
            AdicionarSombra(texto, 4f);
            EstilarRotulo(botao, variante);
            return botao;
        }

        // Rotulo do botao: o dourado leva texto escuro; o resto leva texto claro.
        private static void EstilarRotulo(Button botao, VarianteBotao variante)
        {
            Transform filho = botao.transform.Find("Rotulo");
            if (filho == null) return;
            Text texto = filho.GetComponent<Text>();
            if (texto == null) return;
            Shadow sombra = texto.GetComponent<Shadow>();
            switch (variante)
            {
                case VarianteBotao.Terra:
                    texto.color = Contorno;
                    if (sombra != null) sombra.effectColor = new Color(0f, 0f, 0f, 0f);
                    break;
                case VarianteBotao.Inactivo:
                    texto.color = new Color32(125, 120, 140, 255);
                    if (sombra != null) sombra.effectColor = Contorno;
                    break;
                default:
                    texto.color = Creme;
                    if (sombra != null) sombra.effectColor = Contorno;
                    break;
            }
        }

        /// <summary>Muda o aspecto de um botao (cor e estados ao passar/clicar).</summary>
        public static void DefinirVariante(Button botao, VarianteBotao variante)
        {
            Image fundo = botao.targetGraphic as Image;
            if (fundo == null) return;

            string normal, sobre, premido;
            switch (variante)
            {
                case VarianteBotao.Asfalto:
                    normal = "ui_botao_asfalto"; sobre = "ui_botao_asfalto_sobre"; premido = "ui_botao_asfalto_premido";
                    break;
                case VarianteBotao.Inactivo:
                    normal = sobre = premido = "ui_botao_inactivo";
                    break;
                default:
                    normal = "ui_botao_terra"; sobre = "ui_botao_terra_sobre"; premido = "ui_botao_terra_premido";
                    break;
            }

            fundo.sprite = Sprite(normal);
            SpriteState estados = new SpriteState
            {
                highlightedSprite = Sprite(sobre),
                pressedSprite = Sprite(premido),
                selectedSprite = Sprite(normal),
                disabledSprite = Sprite("ui_botao_inactivo")
            };
            botao.spriteState = estados;
            EstilarRotulo(botao, variante);
        }

        // ---------------------------------------------------------------
        // Internos
        // ---------------------------------------------------------------

        private static void Configurar(Text texto, string conteudo, Font fonte, int tamanho, Color cor, TextAnchor alinhamento)
        {
            texto.font = fonte;
            texto.fontSize = tamanho;
            texto.fontStyle = FontStyle.Normal;
            texto.alignment = alinhamento;
            texto.color = cor;
            texto.raycastTarget = false;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.text = conteudo;
        }

        /// <summary>Sombra de contorno deslocada, como nos sprites do jogo.</summary>
        public static void AdicionarSombra(Text texto, float distancia)
        {
            Shadow sombra = texto.gameObject.AddComponent<Shadow>();
            sombra.effectColor = Contorno;
            sombra.effectDistance = new Vector2(distancia, -distancia);
            sombra.useGraphicAlpha = false;
        }
    }
}
