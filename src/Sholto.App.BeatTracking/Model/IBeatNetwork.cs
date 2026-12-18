namespace Sholto.App.BeatTracking.Model;

/// <summary>The Beat This! network: one spectrogram window in, beat and downbeat logits out.</summary>
public interface IBeatNetwork
{
    /// <summary>Longest window the network accepts (1,500 frames, 30 s).</summary>
    int MaxFrames { get; }

    /// <summary><paramref name="spectrogram"/> is [frames][128] log-mel. Returns one beat and one downbeat
    /// logit per frame ("sum head": beat = out0 + out1, downbeat = out1).</summary>
    BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options);

    /// <summary>Releases the pooled working memory.</summary>
    void TrimMemory();
}
