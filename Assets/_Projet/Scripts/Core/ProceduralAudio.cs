using System;
using UnityEngine;

namespace Projet.Core
{
    /// <summary>
    /// Sons et musique générés par le code au lancement : aucun fichier audio à télécharger,
    /// aucune question de licence. Pour utiliser de vrais sons (Freesound...), il suffit de
    /// glisser un AudioClip dans le champ correspondant de l'Inspector : il remplace le son généré.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;
        public const float MusicLength = 32f; // 4 accords x 4 s, joués 2 fois, en boucle parfaite

        private static AudioClip success, mistake, complete, peel, music, pin;
        private static readonly AudioClip[] cuts = new AudioClip[3];

        public static AudioClip Success => success != null ? success : (success = Make("Succes", SuccessSamples()));
        public static AudioClip Mistake => mistake != null ? mistake : (mistake = Make("Erreur", MistakeSamples()));
        public static AudioClip Complete => complete != null ? complete : (complete = Make("Fin", CompleteSamples()));
        public static AudioClip Peel => peel != null ? peel : (peel = Make("Rabat", PeelSamples(7)));
        public static AudioClip PinPlant => pin != null ? pin : (pin = Make("Epingle_Plantee", PinPlantSamples()));
        public static AudioClip Music => music != null ? music : (music = Make("Musique_Labo", MusicSamples()));

        /// <summary>Un des 3 sons de découpe (variations pour ne pas entendre toujours le même).</summary>
        public static AudioClip Cut(int variation)
        {
            int i = Math.Abs(variation) % cuts.Length;
            if (cuts[i] == null) cuts[i] = Make($"Decoupe_{i + 1}", CutSamples(i + 1));
            return cuts[i];
        }

        private static AudioClip Make(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // --- Générateurs (publics pour les tests) ------------------------------------------------

        /// <summary>Découpe au scalpel : souffle filtré qui descend, avec un petit « squish » grave.</summary>
        public static float[] CutSamples(int seed)
        {
            var rng = new System.Random(seed);
            int n = (int)(0.28f * SampleRate);
            var data = new float[n];
            float low = 0f, prevLow = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float progress = i / (float)n;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float cutoff = Mathf.Lerp(0.55f, 0.08f, progress);           // le filtre se ferme : « shhhk »
                low += cutoff * (noise - low);
                float band = low - prevLow * 0.6f;                           // passe-bande grossier
                prevLow = low;
                float envelope = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * 14f);
                float squish = Mathf.Sin(2f * Mathf.PI * (140f - 60f * progress) * t) * Mathf.Exp(-t * 20f) * 0.35f;
                data[i] = (band * 1.6f + squish) * envelope * 0.7f;
            }
            return Normalize(data, 0.8f);
        }

        /// <summary>Épingle plantée dans le liège : petit « tic » métallique de la pointe, puis « toc » sourd du liège.</summary>
        public static float[] PinPlantSamples()
        {
            var rng = new System.Random(3);
            int n = (int)(0.12f * SampleRate);
            var data = new float[n];
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float tick = Mathf.Sin(2f * Mathf.PI * 3200f * t) * Mathf.Exp(-t * 180f) * 0.5f;      // pointe métallique
                float thud = Mathf.Sin(2f * Mathf.PI * (190f - 300f * t) * t) * Mathf.Exp(-t * 45f); // liège qui encaisse
                float noise = (float)(rng.NextDouble() * 2 - 1);
                low += 0.25f * (noise - low);
                float grain = low * Mathf.Exp(-t * 70f) * 0.6f;                                    // fibres du liège
                data[i] = (tick + thud + grain) * Mathf.Min(1f, t / 0.0015f);
            }
            return Normalize(data, 0.7f);
        }

        /// <summary>Ouverture d'un rabat de peau : froissement doux et irrégulier.</summary>
        public static float[] PeelSamples(int seed)
        {
            var rng = new System.Random(seed);
            int n = (int)(0.55f * SampleRate);
            var data = new float[n];
            float low = 0f, crackle = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                low += 0.12f * (noise - low);
                if (rng.NextDouble() < 0.004) crackle = 1f;                   // petits craquements
                crackle *= 0.995f;
                float envelope = Mathf.Min(1f, t / 0.05f) * Mathf.Exp(-t * 4f);
                data[i] = low * (0.5f + crackle) * envelope;
            }
            return Normalize(data, 0.6f);
        }

        /// <summary>Réussite : deux notes montantes (mi, la).</summary>
        public static float[] SuccessSamples() => Notes(new[] { 659.3f, 880f }, 0.11f, 0.35f, 0.5f, false);

        /// <summary>Erreur : deux notes graves descendantes, un peu « bzz ».</summary>
        public static float[] MistakeSamples() => Notes(new[] { 220f, 174.6f }, 0.16f, 0.25f, 0.55f, true);

        /// <summary>Fin du scénario : arpège de do majeur.</summary>
        public static float[] CompleteSamples() => Notes(new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.14f, 0.8f, 0.55f, false);

        private static float[] Notes(float[] frequencies, float step, float tail, float volume, bool buzzy)
        {
            int n = (int)((step * frequencies.Length + tail) * SampleRate);
            var data = new float[n];
            for (int k = 0; k < frequencies.Length; k++)
            {
                int start = (int)(k * step * SampleRate);
                bool last = k == frequencies.Length - 1;
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    float decay = Mathf.Exp(-t * (last ? 5f : 12f));
                    if (decay < 0.001f) break;
                    float phase = 2f * Mathf.PI * frequencies[k] * t;
                    float tone = Mathf.Sin(phase) + 0.3f * Mathf.Sin(2f * phase) + (buzzy ? 0.25f * Mathf.Sin(3f * phase) : 0.1f * Mathf.Sin(3f * phase));
                    data[i] += tone * decay * Mathf.Min(1f, t / 0.005f);
                }
            }
            return Normalize(data, volume);
        }

        /// <summary>
        /// Musique d'ambiance calme (la mineur, fa, do, sol), 32 s en boucle :
        /// nappe douce + arpège pincé + basse. Volontairement discrète pour ne pas gêner les consignes.
        /// </summary>
        public static float[] MusicSamples()
        {
            float[][] chords =
            {
                new[] { 220f, 261.6f, 329.6f },   // la mineur
                new[] { 174.6f, 220f, 261.6f },   // fa majeur
                new[] { 261.6f, 329.6f, 392f },   // do majeur
                new[] { 196f, 246.9f, 293.7f },   // sol majeur
            };
            const float chordLength = 4f;
            const float noteLength = 0.25f;
            int n = (int)(MusicLength * SampleRate);
            var data = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int chordIndex = (int)(t / chordLength) % chords.Length;
                float[] chord = chords[chordIndex];
                float inChord = t % chordLength;

                // Nappe : fondu d'entrée et de sortie à chaque accord (boucle sans clic)
                float padEnvelope = Mathf.Min(1f, inChord / 0.8f) * Mathf.Min(1f, (chordLength - inChord) / 0.8f);
                float pad = 0f;
                foreach (float f in chord)
                    pad += Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.003f * t);
                pad *= 0.06f * padEnvelope;

                // Arpège : notes de l'accord une octave au-dessus, motif 0-1-2-1
                int noteIndex = (int)(inChord / noteLength);
                int[] pattern = { 0, 1, 2, 1 };
                float freq = chord[pattern[noteIndex % pattern.Length]] * 2f;
                float inNote = inChord - noteIndex * noteLength;
                float pluck = Mathf.Sin(2f * Mathf.PI * freq * inNote) * Mathf.Exp(-inNote * 6f) * Mathf.Min(1f, inNote / 0.004f);
                float arp = pluck * 0.12f * Mathf.Min(1f, (chordLength - inChord) / 0.05f);

                // Basse : fondamentale grave, longue
                float bass = Mathf.Sin(2f * Mathf.PI * chord[0] * 0.5f * t) * Mathf.Exp(-inChord * 0.6f) * 0.18f * Mathf.Min(1f, inChord / 0.02f);

                data[i] = pad + arp + bass;
            }
            return Normalize(data, 0.5f);
        }

        private static float[] Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
            if (max <= 0f) return data;
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
            return data;
        }
    }
}
