using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HablaConmigo.Activities;
using HablaConmigo.Core;
using HablaConmigo.Data;
using UnityEditor;
using UnityEngine;

namespace HablaConmigo.Editor
{
    public struct CardImportSummary
    {
        public int totalRows;
        public int createdCount;
        public int updatedCount;
        public int generatedSpritesCount;
        public int curatedQuizCount;
        public int linkedAudioCount;
        public int linkedClueAudioCount;
        public int skippedCount;
    }

    public static class WordCardCsvImporter
    {
        internal const string CsvRelativePath = "Tools/cards_base.csv";
        internal const string CardsDataDir = "Assets/_Project/Data/Cards";
        internal const string CardsCatalogPath = CardsDataDir + "/WordCardCatalog.asset";
        internal const string CardsSpriteDir = "Assets/_Project/Art/UI/Cards";
        internal const string AudioRootDir = "Assets/_Project/Art/Audio";
        internal const string CluesAudioDir = "Assets/_Project/Art/Audio/Clues";

        private static readonly Color WarmPaper = Sprint1SceneSetup.Hex("#FAF7F0");
        private static readonly Color TextDark = Sprint1SceneSetup.Hex("#2C3A47");

        private static readonly Dictionary<string, string> DefaultHints = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Familia
            { "fam_mama", "Es la mujer que te cuida y te abraza en casa." },
            { "fam_papa", "Es el hombre que te acompaña y juega contigo en casa." },
            { "fam_bebe", "Es el más pequeñito de la casa y necesita muchos mimos." },
            { "fam_abuelo", "Es el papá de tu mamá o de tu papá y cuenta buenas historias." },
            { "fam_abuela", "Es la mamá de tu mamá o de tu papá y da abrazos muy cálidos." },
            { "fam_hermano", "Es un niño que vive en tu misma familia." },
            { "fam_hermana", "Es una niña que vive en tu misma familia." },
            { "fam_tio", "Es un familiar que es hermano de tu mamá o de tu papá." },
            { "fam_tia", "Es una familiar que es hermana de tu mamá o de tu papá." },
            { "fam_amigo", "Es una persona con la que te gusta jugar y compartir." },
            { "fam_maestra", "Es la persona que te enseña cosas nuevas en la escuela." },
            { "fam_familia", "Son todas las personas que se quieren y viven o se cuidan juntas." },
            // Objetos
            { "obj_pelota", "Es redonda, rebota y sirve para lanzar o patear." },
            { "obj_agua", "Es fresca, transparente y la tomamos cuando tenemos sed." },
            { "obj_vaso", "Sirve para servir agua, leche o jugo y tomar." },
            { "obj_cama", "Es suave y nos acostamos ahí cuando toca dormir." },
            { "obj_zapato", "Nos lo ponemos en los pies antes de salir a caminar." },
            { "obj_auto", "Tiene cuatro ruedas y nos lleva de viaje por la calle." },
            { "obj_cuchara", "Nos ayuda a tomar la sopa o el cereal." },
            { "obj_plato", "Ahí servimos nuestra comida en la mesa." },
            { "obj_libro", "Tiene páginas con dibujos y cuentos para leer." },
            { "obj_silla", "Tiene patas y respaldo y sirve para sentarse." },
            { "obj_mesa", "Ponemos los platos o dibujamos encima de ella." },
            { "obj_jabon", "Hace espuma con el agua para dejar limpias las manos." },
            { "obj_cepillo", "Nos ayuda a cuidar los dientes o peinar el cabello." },
            { "obj_mochila", "La llevamos en la espalda para guardar útiles o juguetes." },
            { "obj_llave", "Es pequeña y sirve para abrir puertas." },
            { "obj_juguete", "Lo usamos para imaginar y divertirnos jugando." },
            // Animales
            { "ani_perro", "Es un amigo peludo que mueve la cola cuando está contento." },
            { "ani_gato", "Es suave, ágil y le gusta dormir en lugares calentitos." },
            { "ani_pato", "Tiene pico plano y le encanta nadar en el agua." },
            { "ani_vaca", "Vive en el campo y nos da la leche." },
            { "ani_pez", "Tiene aletas y nada todo el día bajo el agua." },
            { "ani_pajaro", "Tiene plumas y alas para volar por el cielo." },
            { "ani_pollo", "Es un ave pequeñita del corral con plumas suaves." },
            { "ani_conejo", "Tiene orejas largas y se mueve dando saltitos." },
            { "ani_caballo", "Es grande, fuerte y corre muy rápido por el campo." },
            { "ani_cerdo", "Es rosado, vive en la granja y tiene la colita enroscada." },
            { "ani_oso", "Es grande y peludo, y le gusta mucho la miel." },
            { "ani_leon", "Tiene una gran melena y vive en la sabana." },
            { "ani_elefante", "Es enorme, tiene orejas grandes y una trompa larga." },
            { "ani_mariposa", "Tiene alas de colores y vuela cerca de las flores." },
            { "ani_tortuga", "Camina muy despacito y lleva su caparazón encima." },
            { "ani_rana", "Es verde, vive cerca del agua y da grandes saltos." },
            // Comida
            { "com_manzana", "Es una fruta redonda, crujiente y dulce." },
            { "com_platano", "Es una fruta amarilla y alargada que pelamos antes de comer." },
            { "com_pan", "Es blandito y sabroso, lo comemos en el desayuno o la merienda." },
            { "com_leche", "Es una bebida blanca y nutritiva que tomamos en vaso." },
            { "com_galleta", "Es pequeñita, dulce y crujiente para la merienda." },
            { "com_jugo", "Es una bebida dulce hecha con frutas ricas." },
            { "com_queso", "Está hecho de leche y combina muy bien con el pan." },
            { "com_huevo", "Tiene cáscara dura por fuera y se cocina en el desayuno." },
            { "com_arroz", "Son granitos blancos que acompañan muchas comidas." },
            { "com_sopa", "Es calentita y la tomamos con cuchara en un tazón." },
            { "com_pastel", "Es dulce, esponjoso y lo compartimos en los cumpleaños." },
            { "com_naranja", "Es redonda, jugosa y del color que lleva su nombre." },
            { "com_fresa", "Es una fruta roja pequeñita con semillitas por fuera." },
            { "com_uva", "Son bolitas dulces que vienen juntas en un racimo." },
            { "com_zanahoria", "Es alargada, crujiente y de color naranja." },
            { "com_helado", "Es muy frío y dulce, ideal para un día caluroso." },
            // Acciones
            { "acc_comer", "Es lo que hacemos con los alimentos cuando tenemos hambre." },
            { "acc_beber", "Es lo que hacemos con agua, leche o jugo cuando tenemos sed." },
            { "acc_dormir", "Es descansar con los ojos cerrados en la cama por la noche." },
            { "acc_jugar", "Es divertirse con bloques, pelotas o con amigos." },
            { "acc_abrir", "Es mover una puerta o una caja para ver lo que hay dentro." },
            { "acc_dar", "Es entregar algo con cariño en la mano de otra persona." },
            { "acc_caminar", "Es avanzar paso a paso con calma usando los pies." },
            { "acc_correr", "Es mover las piernas rápido para llegar antes." },
            { "acc_saltar", "Es impulsarse con los pies para subir un poquito del suelo." },
            { "acc_cantar", "Es usar la voz con música y ritmo para una canción." },
            { "acc_lavar", "Es limpiar las manos o la cara con agua y jabón." },
            { "acc_cerrar", "Es juntar de nuevo una puerta, un libro o una caja." },
            { "acc_leer", "Es mirar las letras y los dibujos de un libro o cuento." },
            { "acc_dibujar", "Es crear líneas y figuras con lápices o crayones en papel." },
            { "acc_pedir", "Es decir con palabras cuando necesitamos ayuda o algo." },
            { "acc_ayudar", "Es acompañar y colaborar con alguien que lo necesita." },
            // Emociones
            { "emo_feliz", "Es lo que sentimos cuando algo bonito nos hace sonreír." },
            { "emo_triste", "Es lo que sentimos cuando extrañamos algo o nos dan ganas de llorar." },
            { "emo_enojado", "Es lo que sentimos cuando algo no nos gusta y fruncimos el ceño." },
            { "emo_asustado", "Es lo que sentimos cuando algo inesperado nos da temor." },
            { "emo_cansado", "Es lo que sentimos cuando jugamos mucho y queremos descansar." },
            { "emo_sorprendido", "Es lo que sentimos cuando pasa algo que no esperábamos." },
            { "emo_tranquilo", "Es sentirse en calma, seguro y respirando despacito." },
            { "emo_emocionado", "Es sentir mucha alegría y energía porque algo bueno viene." },
            { "emo_carinoso", "Es sentir ternura y ganas de dar un abrazo amable." },
            { "emo_orgulloso", "Es sentirse muy contento por algo que lograste hacer." },
            { "emo_curioso", "Es tener ganas de mirar, preguntar y descubrir algo nuevo." },
            { "emo_apenado", "Es sentirse un poquito tímido o con vergüenza suave." },
            { "emo_aburrido", "Es sentir que no sabemos qué hacer todavía." },
            { "emo_confundido", "Es cuando algo no está claro y necesitamos una pista más." }
        };

        // Compact 5x7 uppercase bitmap font supporting Spanish accents for crisp temporary card labels.
        private static readonly Dictionary<char, string[]> Glyph5x7 = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
            ['C'] = new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" },
            ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
            ['G'] = new[] { "01111", "10000", "10000", "10111", "10001", "10001", "01111" },
            ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['I'] = new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" },
            ['J'] = new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" },
            ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
            ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
            ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
            ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
            ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
            ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
            ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "11011", "10001" },
            ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
            ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
            ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
            ['0'] = new[] { "01110", "10011", "10101", "10101", "11001", "10001", "01110" },
            ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            ['2'] = new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" },
            ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
            ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
            ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" },
            ['-'] = new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
            [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" }
        };

        public static CardImportSummary SyncFromCsv(bool silent = false)
        {
            var summary = new CardImportSummary();
            string fullCsvPath = Path.Combine(Directory.GetCurrentDirectory(), CsvRelativePath);
            if (!File.Exists(fullCsvPath))
            {
                throw new FileNotFoundException($"No se encontró el archivo CSV de tarjetas en '{fullCsvPath}'.");
            }

            Sprint1SceneSetup.EnsureFolder(CardsDataDir);
            Sprint1SceneSetup.EnsureFolder(CardsSpriteDir);
            Sprint1SceneSetup.EnsureFolder(AudioRootDir);
            Sprint1SceneSetup.EnsureFolder(CluesAudioDir);

            Dictionary<string, AudioClip> audioById = BuildAudioClipMap();
            Dictionary<string, AudioClip> cluesById = BuildClueAudioClipMap();

            string[] lines = File.ReadAllLines(fullCsvPath, Encoding.UTF8);
            var catalogCards = new List<WordCardSO>();
            var syncedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int colId = 0;
            int colWord = 1;
            int colCategory = 2;
            int colStar = 3;
            int colTts = 4;
            int colMagicBox = -1;
            int colHint = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                if (i == 0 && rawLine.Length > 0 && rawLine[0] == '\uFEFF')
                {
                    rawLine = rawLine.Substring(1);
                }
                if (string.IsNullOrWhiteSpace(rawLine)) continue;

                List<string> cols = ParseCsvLine(rawLine);
                if (cols.Count < 4)
                {
                    summary.skippedCount++;
                    continue;
                }

                string firstCol = cols[0].Trim();
                if (i == 0 && string.Equals(firstCol, "id", StringComparison.OrdinalIgnoreCase))
                {
                    for (int h = 0; h < cols.Count; h++)
                    {
                        string header = cols[h].Trim().ToLowerInvariant();
                        switch (header)
                        {
                            case "id": colId = h; break;
                            case "word": colWord = h; break;
                            case "category": colCategory = h; break;
                            case "star_level": colStar = h; break;
                            case "tts_text": colTts = h; break;
                            case "magic_box_quiz": colMagicBox = h; break;
                            case "audio_hint": colHint = h; break;
                        }
                    }
                    continue; // Header row.
                }

                string id = GetCol(cols, colId);
                string word = GetCol(cols, colWord);
                string categoryStr = GetCol(cols, colCategory);
                string starStr = GetCol(cols, colStar);
                string ttsText = colTts >= 0 ? GetCol(cols, colTts) : word;
                string magicBoxStr = colMagicBox >= 0 ? GetCol(cols, colMagicBox) : string.Empty;
                string csvHint = colHint >= 0 ? GetCol(cols, colHint) : string.Empty;

                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(word))
                {
                    summary.skippedCount++;
                    continue;
                }

                if (!Enum.TryParse(categoryStr, true, out WordCategory category))
                {
                    Debug.LogWarning($"[WordCardCsvImporter] Categoría inválida '{categoryStr}' para '{id}', omitida.");
                    summary.skippedCount++;
                    continue;
                }

                int starInt = 1;
                int.TryParse(starStr, out starInt);
                StarLevel starLevel = starInt >= 3 ? StarLevel.ThreeStars : (starInt == 2 ? StarLevel.TwoStars : StarLevel.OneStar);

                string assetPath = $"{CardsDataDir}/Card_{id}.asset";
                WordCardSO card = AssetDatabase.LoadAssetAtPath<WordCardSO>(assetPath);
                bool isNew = card == null;
                if (isNew)
                {
                    card = ScriptableObject.CreateInstance<WordCardSO>();
                    AssetDatabase.CreateAsset(card, assetPath);
                    summary.createdCount++;
                }
                else
                {
                    summary.updatedCount++;
                }

                card.id = id;
                card.displayWord = word;
                card.category = category;
                card.minStarLevel = starLevel;
                card.ttsText = string.IsNullOrWhiteSpace(ttsText) ? word : ttsText;
                card.isCustom = false;

                if (!string.IsNullOrWhiteSpace(csvHint))
                {
                    card.audioHint = csvHint;
                }
                else if (string.IsNullOrWhiteSpace(card.audioHint) && DefaultHints.TryGetValue(id, out string defaultHint))
                {
                    card.audioHint = defaultHint;
                }

                // Generate or refresh clean temp sprite without overwriting future custom illustrations.
                string tempSpritePath = $"{CardsSpriteDir}/Card_{id}.png";
                string existingImgPath = card.image != null ? AssetDatabase.GetAssetPath(card.image) : string.Empty;
                bool canAssignTempSprite = card.image == null || string.Equals(existingImgPath, tempSpritePath, StringComparison.OrdinalIgnoreCase);

                if (canAssignTempSprite)
                {
                    Sprite tempSprite = WriteAndLoadCardSprite(tempSpritePath, id, word, category);
                    if (tempSprite != null)
                    {
                        card.image = tempSprite;
                        summary.generatedSpritesCount++;
                    }
                }

                if (audioById.TryGetValue(id, out AudioClip clip))
                {
                    card.voiceClip = clip;
                    summary.linkedAudioCount++;
                }

                if (cluesById.TryGetValue(id, out AudioClip clueClip))
                {
                    card.clueAudioClip = clueClip;
                    summary.linkedClueAudioCount++;
                }

                bool curatedForMagicBox = ParseBoolFlag(magicBoxStr);
                if (category == WordCategory.Familia)
                {
                    curatedForMagicBox = false;
                }
                card.includeInMagicBoxQuiz = curatedForMagicBox;
                if (curatedForMagicBox)
                {
                    summary.curatedQuizCount++;
                }

                EditorUtility.SetDirty(card);
                catalogCards.Add(card);
                syncedIds.Add(id);
                summary.totalRows++;
            }

            // Preserve any custom caregiver cards already present in Data/Cards/.
            string[] existingGuids = AssetDatabase.FindAssets("t:WordCardSO", new[] { CardsDataDir });
            for (int i = 0; i < existingGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(existingGuids[i]);
                WordCardSO existingCard = AssetDatabase.LoadAssetAtPath<WordCardSO>(path);
                if (existingCard != null && existingCard.isCustom && !syncedIds.Contains(existingCard.id ?? string.Empty))
                {
                    catalogCards.Add(existingCard);
                }
            }

            WordCardCatalogSO catalog = Sprint1SceneSetup.GetOrCreateAsset<WordCardCatalogSO>(CardsCatalogPath);
            catalog.cards = catalogCards;
            EditorUtility.SetDirty(catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg =
                $"Tarjetas sincronizadas: {summary.totalRows} (nuevas: {summary.createdCount}, actualizadas: {summary.updatedCount})\n" +
                $"Sprites temporales generados: {summary.generatedSpritesCount}\n" +
                $"Curadas para Caja Mágica (magic_box_quiz=true): {summary.curatedQuizCount}\n" +
                $"Clips de voz vinculados: {summary.linkedAudioCount}\n" +
                $"Clips de pista Caja Mágica (<id>_clue): {summary.linkedClueAudioCount}" +
                (summary.skippedCount > 0 ? $"\nFilas omitidas: {summary.skippedCount}" : string.Empty);

            Debug.Log("[WordCardCsvImporter]\n" + msg);
            if (!silent)
            {
                EditorUtility.DisplayDialog("Sincronizar Tarjetas desde CSV", msg, "Listo");
            }

            return summary;
        }

        private static string GetCol(List<string> cols, int index)
        {
            return index >= 0 && index < cols.Count ? cols[index].Trim() : string.Empty;
        }

        private static bool ParseBoolFlag(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string norm = value.Trim().ToLowerInvariant();
            return norm == "true" || norm == "1" || norm == "si" || norm == "sí" || norm == "yes";
        }

        internal static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            if (line == null) return result;

            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            result.Add(current.ToString());
            return result;
        }

        private static Dictionary<string, AudioClip> BuildAudioClipMap()
        {
            var map = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(AudioRootDir)) return map;

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRootDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]).Replace('\\', '/');
                if (path.StartsWith(CluesAudioDir + "/", StringComparison.OrdinalIgnoreCase)) continue;

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                string stem = Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrWhiteSpace(stem) && !map.ContainsKey(stem))
                {
                    map[stem] = clip;
                }
            }

            return map;
        }

        private static Dictionary<string, AudioClip> BuildClueAudioClipMap()
        {
            var map = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            if (!AssetDatabase.IsValidFolder(CluesAudioDir)) return map;

            const string clueSuffix = "_clue";
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { CluesAudioDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                string stem = Path.GetFileNameWithoutExtension(path);
                if (string.IsNullOrWhiteSpace(stem) || !stem.EndsWith(clueSuffix, StringComparison.OrdinalIgnoreCase)) continue;

                string id = stem.Substring(0, stem.Length - clueSuffix.Length);
                if (!string.IsNullOrWhiteSpace(id) && !map.ContainsKey(id))
                {
                    map[id] = clip;
                }
            }

            return map;
        }

        private static Sprite WriteAndLoadCardSprite(string assetPath, string id, string displayWord, WordCategory category)
        {
            Texture2D tex = DrawCardTexture(256, id, displayWord, category);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 256f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D DrawCardTexture(int s, string id, string word, WordCategory category)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[s * s]);

            Color baseColor = ActivityProfileHelper.GetCategoryColor(category);
            Color softTint = Color.Lerp(baseColor, WarmPaper, 0.72f);
            Color midTint = Color.Lerp(baseColor, WarmPaper, 0.42f);

            // Outer rounded card border + warm inner surface.
            FillRoundedRect(tex, 6f, 6f, s - 12f, s - 12f, 28f, baseColor);
            FillRoundedRect(tex, 16f, 16f, s - 32f, s - 32f, 22f, softTint);

            // Subtle deterministic badge offset so cards in the same category feel distinct.
            int hash = Math.Abs(id != null ? id.GetHashCode() : 0);
            float dotX = 48f + (hash % 5) * 10f;
            float dotY = 196f + ((hash / 5) % 3) * 8f;
            FillCircle(tex, new Vector2(dotX, dotY), 10f, midTint);
            FillCircle(tex, new Vector2(s - dotX, 178f + (hash % 3) * 12f), 7f, midTint);

            // Category geometric illustration in the upper area (center ~ 128, 158).
            DrawCategoryIcon(tex, new Vector2(s * 0.5f, 158f), category, baseColor, midTint);

            // Crisp bottom label ribbon so cards remain distinguishable even in image-only rounds.
            FillRoundedRect(tex, 26f, 28f, s - 52f, 62f, 16f, WarmPaper);
            DrawBitmapLabel(tex, (word ?? id ?? string.Empty).ToUpperInvariant(), new Vector2(s * 0.5f, 59f), s - 72f, TextDark);

            tex.Apply();
            return tex;
        }

        private static void DrawCategoryIcon(Texture2D tex, Vector2 c, WordCategory category, Color main, Color accent)
        {
            FillCircle(tex, c, 54f, WarmPaper);

            switch (category)
            {
                case WordCategory.Familia:
                    // Cozy house + heart dot.
                    FillRoundedRect(tex, c.x - 28f, c.y - 26f, 56f, 38f, 6f, main);
                    FillTriangle(tex, new Vector2(c.x - 36f, c.y + 8f), new Vector2(c.x + 36f, c.y + 8f), new Vector2(c.x, c.y + 38f), accent);
                    FillRoundedRect(tex, c.x - 9f, c.y - 26f, 18f, 24f, 4f, WarmPaper);
                    break;

                case WordCategory.Objetos:
                    // Playful layered cube/ball emblem.
                    FillCircle(tex, c + new Vector2(-10f, -6f), 26f, main);
                    FillRoundedRect(tex, c.x + 2f, c.y - 24f, 28f, 42f, 8f, accent);
                    FillCircle(tex, c + new Vector2(-16f, 2f), 8f, WarmPaper);
                    break;

                case WordCategory.Animales:
                    // Friendly paw print.
                    FillEllipse(tex, c + new Vector2(0f, -10f), 22f, 17f, main);
                    FillCircle(tex, c + new Vector2(-22f, 14f), 9f, main);
                    FillCircle(tex, c + new Vector2(-8f, 25f), 9f, main);
                    FillCircle(tex, c + new Vector2(8f, 25f), 9f, main);
                    FillCircle(tex, c + new Vector2(22f, 14f), 9f, main);
                    break;

                case WordCategory.Comida:
                    // Warm apple/fruit + leaf.
                    FillCircle(tex, c + new Vector2(-6f, -6f), 24f, main);
                    FillCircle(tex, c + new Vector2(8f, -6f), 24f, main);
                    FillRoundedRect(tex, c.x - 3f, c.y + 18f, 6f, 16f, 3f, TextDark);
                    FillEllipse(tex, c + new Vector2(14f, 26f), 14f, 7f, Sprint1SceneSetup.SuccessGreen);
                    break;

                case WordCategory.Acciones:
                    // Play chevron + motion ring.
                    FillCircle(tex, c, 34f, accent);
                    FillTriangle(tex, new Vector2(c.x - 10f, c.y - 20f), new Vector2(c.x - 10f, c.y + 20f), new Vector2(c.x + 22f, c.y), WarmPaper);
                    break;

                case WordCategory.Emociones:
                    // Friendly smiling emblem.
                    FillCircle(tex, c, 34f, main);
                    FillCircle(tex, c + new Vector2(-12f, 8f), 5f, WarmPaper);
                    FillCircle(tex, c + new Vector2(12f, 8f), 5f, WarmPaper);
                    FillHalfEllipse(tex, c + new Vector2(0f, -6f), 16f, 12f, WarmPaper);
                    break;
            }
        }

        private static void DrawBitmapLabel(Texture2D tex, string upperText, Vector2 center, float maxWidth, Color color)
        {
            if (string.IsNullOrEmpty(upperText)) return;

            int len = upperText.Length;
            int rawUnitsWidth = len * 6 - 1;
            int scale = Mathf.FloorToInt(maxWidth / Mathf.Max(1, rawUnitsWidth));
            scale = Mathf.Clamp(scale, 2, 4);

            int textW = rawUnitsWidth * scale;
            int textH = 7 * scale;
            int startX = Mathf.RoundToInt(center.x - textW * 0.5f);
            int startY = Mathf.RoundToInt(center.y - textH * 0.5f);

            for (int i = 0; i < len; i++)
            {
                char raw = upperText[i];
                char baseChar = NormalizeGlyphChar(raw, out bool hasAcute, out bool hasTilde, out bool hasUmlaut);
                if (!Glyph5x7.TryGetValue(baseChar, out string[] rows))
                {
                    rows = Glyph5x7[' '];
                }

                int gx = startX + i * 6 * scale;
                for (int r = 0; r < 7; r++)
                {
                    string row = rows[r];
                    int py = startY + (6 - r) * scale;
                    for (int col = 0; col < 5; col++)
                    {
                        if (row[col] == '1')
                        {
                            FillSolidRect(tex, gx + col * scale, py, scale, scale, color);
                        }
                    }
                }

                // Diacritics drawn cleanly above the glyph (Spanish accents & Ñ).
                int accentY = startY + 7 * scale + 1;
                if (hasAcute)
                {
                    FillSolidRect(tex, gx + 2 * scale, accentY, scale, scale, color);
                    FillSolidRect(tex, gx + 3 * scale, accentY + scale, scale, scale, color);
                }
                else if (hasTilde)
                {
                    FillSolidRect(tex, gx + scale, accentY, 3 * scale, Mathf.Max(1, scale - 1), color);
                }
                else if (hasUmlaut)
                {
                    FillSolidRect(tex, gx + scale, accentY, scale, scale, color);
                    FillSolidRect(tex, gx + 3 * scale, accentY, scale, scale, color);
                }
            }
        }

        private static char NormalizeGlyphChar(char c, out bool hasAcute, out bool hasTilde, out bool hasUmlaut)
        {
            hasAcute = false;
            hasTilde = false;
            hasUmlaut = false;
            switch (c)
            {
                case 'Á': hasAcute = true; return 'A';
                case 'É': hasAcute = true; return 'E';
                case 'Í': hasAcute = true; return 'I';
                case 'Ó': hasAcute = true; return 'O';
                case 'Ú': hasAcute = true; return 'U';
                case 'Ñ': hasTilde = true; return 'N';
                case 'Ü': hasUmlaut = true; return 'U';
                default: return c;
            }
        }

        private static void FillSolidRect(Texture2D tex, int x0, int y0, int w, int h, Color color)
        {
            int maxX = Mathf.Min(tex.width - 1, x0 + w - 1);
            int maxY = Mathf.Min(tex.height - 1, y0 + h - 1);
            for (int y = Mathf.Max(0, y0); y <= maxY; y++)
            {
                for (int x = Mathf.Max(0, x0); x <= maxX; x++)
                {
                    tex.SetPixel(x, y, color);
                }
            }
        }

        private static void FillRoundedRect(Texture2D tex, float x0, float y0, float width, float height, float r, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(x0 - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(x0 + width + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(y0 - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(y0 + height + 2));
            Vector2 center = new Vector2(x0 + width * 0.5f, y0 + height * 0.5f);
            Vector2 half = new Vector2(Mathf.Max(0f, width * 0.5f - r), Mathf.Max(0f, height * 0.5f - r));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 d = new Vector2(Mathf.Abs(x + 0.5f - center.x) - half.x, Mathf.Abs(y + 0.5f - center.y) - half.y);
                    float dist = Vector2.Distance(Vector2.Max(d, Vector2.zero), Vector2.zero) + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void FillCircle(Texture2D tex, Vector2 center, float radius, Color color)
            => FillEllipse(tex, center, radius, radius, color);

        private static void FillEllipse(Texture2D tex, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + rx + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + ry + 2));
            float approxR = Mathf.Min(rx, ry);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x + 0.5f - center.x) / rx;
                    float dy = (y + 0.5f - center.y) / ry;
                    float dist = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * approxR;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void FillHalfEllipse(Texture2D tex, Vector2 center, float rx, float ry, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - rx - 2));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + rx + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - ry - 2));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + 2));
            float approxR = Mathf.Min(rx, ry);

            for (int y = minY; y <= maxY; y++)
            {
                if (y + 0.5f > center.y) continue;
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x + 0.5f - center.x) / rx;
                    float dy = (y + 0.5f - center.y) / ry;
                    float dist = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * approxR;
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0.01f) BlendPixel(tex, x, y, new Color(color.r, color.g, color.b, color.a * a));
                }
            }
        }

        private static void FillTriangle(Texture2D tex, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Cross(p - b, a - b);
                    float d2 = Cross(p - c, b - c);
                    float d3 = Cross(p - a, c - a);
                    bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                    bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                    if (!(hasNeg && hasPos))
                    {
                        BlendPixel(tex, x, y, color);
                    }
                }
            }
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA < 0.001f) return;
            Color outRgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            tex.SetPixel(x, y, new Color(outRgb.r, outRgb.g, outRgb.b, outA));
        }
    }
}
