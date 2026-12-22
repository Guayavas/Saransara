#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *s_synthesizer = nil;

static AVSpeechSynthesizer *GetSynthesizer(void)
{
    if (s_synthesizer == nil)
    {
        s_synthesizer = [[AVSpeechSynthesizer alloc] init];
    }
    return s_synthesizer;
}

extern "C" void _HablaConmigo_TTSSpeak(const char *text, const char *lang)
{
    if (text == NULL || text[0] == '\0') return;

    NSString *message = [NSString stringWithUTF8String:text];
    if (message.length == 0) return;

    NSString *languageTag = (lang != NULL && lang[0] != '\0')
        ? [NSString stringWithUTF8String:lang]
        : @"es-MX";

    dispatch_async(dispatch_get_main_queue(), ^{
        AVSpeechSynthesizer *synth = GetSynthesizer();
        if (synth.isSpeaking)
        {
            [synth stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        }

        AVSpeechUtterance *utterance = [AVSpeechUtterance speechUtteranceWithString:message];
        AVSpeechSynthesisVoice *voice = [AVSpeechSynthesisVoice voiceWithLanguage:languageTag];
        if (voice == nil)
        {
            voice = [AVSpeechSynthesisVoice voiceWithLanguage:@"es-MX"];
        }
        utterance.voice = voice;
        utterance.rate = 0.46f;
        [synth speakUtterance:utterance];
    });
}

extern "C" void _HablaConmigo_TTSStop(void)
{
    if (s_synthesizer == nil) return;

    dispatch_async(dispatch_get_main_queue(), ^{
        if (s_synthesizer.isSpeaking)
        {
            [s_synthesizer stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        }
    });
}
