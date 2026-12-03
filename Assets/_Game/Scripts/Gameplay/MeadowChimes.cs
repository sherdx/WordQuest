using UnityEngine;

namespace WordQuest.Meadow
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class MeadowChimes : MonoBehaviour
    {
        private AudioSource speaker;
        private AudioClip launch, tryAgain, letter, word, finish;

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            launch = Notes("Pop", .08f, 340);
            tryAgain = Notes("Try again", .12f, 330, 294);
            letter = Notes("Letter", .12f, 523, 659);
            word = Notes("Word", .14f, 523, 659, 784);
            finish = Notes("Trail complete", .16f, 523, 659, 784, 1047);
        }

        private static AudioClip Notes(string name,float beat, params float[] pitches)
        {
            const int rate = 22050;
            int stride = Mathf.RoundToInt(rate * beat);
            var samples = new float[stride * pitches.Length];
            for (int n=0; n<pitches.Length; n++)
                for (int i=0; i<stride; i++)
                {
                    float t = (float)i / rate;
                    float phase = 2 * Mathf.PI * pitches[n] * t;
                    float envelope = Mathf.Min(1,t/.008f) * Mathf.Exp(-4*t/beat) * Mathf.Min(1,(stride-i)/(rate*.008f));
                    samples[n*stride+i] = envelope * (Mathf.Sin(phase) + .22f*Mathf.Sin(phase*2)) * .22f;
                }
            var clip = AudioClip.Create(name,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Shoot() => speaker.PlayOneShot(launch);
        public void Reply(HitResult hit,bool won)
        {
            var clip = won ? finish : hit == HitResult.Mismatch ? tryAgain : hit == HitResult.Inserted ? letter : word;
            speaker.PlayOneShot(clip);
        }
        private void OnDestroy()
        {
            foreach (var clip in new[] {launch,tryAgain,letter,word,finish}) if (clip) Destroy(clip);
        }
    }
}
