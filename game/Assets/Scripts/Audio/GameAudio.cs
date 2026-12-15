using UnityEngine;

namespace JuegoChoques.Audio
{
    /// <summary>
    /// Motor, viento, choques y aviso de misión, todos generados por código.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        AudioSource engine, wind, oneShots;
        AudioClip[] crashes;
        AudioClip missionCue;
        CarController car;
        Rigidbody body;
        float pitch = 0.6f;

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioSource Source(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (loop) source.Play();
            return source;
        }

        void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            engine = Source(Clip("Engine", SoundSynth.Engine()), true);
            engine.volume = 0f;
            wind = Source(Clip("Wind", SoundSynth.Wind()), true);
            wind.volume = AudioMix.WindVolume(0f, 1f);
            oneShots = Source(null, false);

            crashes = new AudioClip[3];
            for (int i = 0; i < crashes.Length; i++) crashes[i] = Clip("Crash" + i, SoundSynth.Crash(100 + i));
            missionCue = Clip("MissionCue", SoundSynth.MissionCue());
        }

        /// <summary>Empieza a sonar el motor de este carro; null lo apaga.</summary>
        public void Follow(CarController target, Rigidbody targetBody)
        {
            car = target;
            body = targetBody;
            pitch = 0.6f;
        }

        public void Crash(float impactSpeed)
        {
            float volume = AudioMix.CrashVolume(impactSpeed);
            if (volume <= 0f) return;
            oneShots.pitch = AudioMix.CrashPitch(impactSpeed);
            oneShots.PlayOneShot(crashes[Random.Range(0, crashes.Length)], volume);
        }

        public void MissionPassed()
        {
            oneShots.pitch = 1f;
            oneShots.PlayOneShot(missionCue, 0.7f);
        }

        void Update()
        {
            float speed = body != null ? body.linearVelocity.magnitude : 0f;
            float maxSpeed = car != null ? car.maxSpeed : 1f;
            bool running = car != null && !car.Wrecked;
            float throttle = running ? car.Throttle : 0f;

            float targetPitch = AudioMix.EnginePitch(speed, maxSpeed, throttle);
            pitch = Mathf.MoveTowards(pitch, targetPitch, 1.5f * Time.deltaTime);
            engine.pitch = pitch;
            float engineTarget = running ? AudioMix.EngineVolume(throttle) : 0f;
            engine.volume = Mathf.MoveTowards(engine.volume, engineTarget, Time.deltaTime);
            wind.volume = Mathf.MoveTowards(wind.volume, AudioMix.WindVolume(speed, maxSpeed), Time.deltaTime);
        }
    }
}
