using UnityEngine;

public class BiomeWeather : MonoBehaviour
{
    private ParticleSystem particles;
    public void Configure(SurvivalBiome biome)
    {
        if (particles == null)
        {
            var root = new GameObject("Biome weather"); root.transform.SetParent(transform, false); root.transform.localPosition = new Vector3(0, 0, 10);
            particles = root.AddComponent<ParticleSystem>();
        }
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        bool snow = biome.weather == "snow", firefly = biome.weather == "fireflies", embers = biome.weather == "embers";
        var main = particles.main; main.loop = true; main.maxParticles = snow ? 64 : 36; main.startLifetime = snow ? 7 : 5;
        main.startSize = firefly ? 0.07f : snow ? 0.06f : 0.045f; main.startSpeed = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = snow ? new Color(0.9f, 0.97f, 1, 0.3f) : firefly ? new Color(0.8f, 1, 0.65f, 0.38f) : embers ? new Color(1, 0.55f, 0.2f, 0.28f) : new Color(0.9f, 0.75f, 0.5f, 0.2f);
        var emission = particles.emission; emission.rateOverTime = snow ? 8 : 5;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(28, 17, 0);
        var velocity = particles.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = snow ? -0.13f : 0.08f; velocity.y = snow ? -0.45f : firefly ? 0.03f : 0.15f; velocity.z = 0;
        var fade = particles.colorOverLifetime; fade.enabled = true;
        var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) }); fade.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = biome.weatherMaterial; renderer.sortingLayerName = "Gun"; renderer.sortingOrder = 1;
        particles.Play();
    }
}
