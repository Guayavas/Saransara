#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>

typedef void (*HCTTSCompletionCallback)(int utteranceId);

static HCTTSCompletionCallback s_completionCallback = NULL;
static AVSpeechSynthesizer *s_synthesizer = nil;
static AVSpeechUtterance *s_activeUtterance = nil;
static int s_activeUtteranceId = 0;

@interface HCTTSDelegate : NSObject <AVSpeechSynthesizerDelegate>
@end

@implementation HCTTSDelegate

- (void)completeUtterance:(AVSpeechUtterance *)utterance
{
    if (s_activeUtterance == nil || utterance != s_activeUtterance)
    {
        return;
    }

    int finishedId = s_activeUtteranceId;
    s_activeUtterance = nil;
    s_activeUtteranceId = 0;

    if (s_completionCallback != NULL && finishedId > 0)
    {
        s_completionCallback(finishedId);
    }
}

- (void)speechSynthesizer:(AVSpeechSynthesizer *)synthesizer didFinishSpeechUtterance:(AVSpeechUtterance *)utterance
{
    (void)synthesizer;
    [self completeUtterance:utterance];
}

- (void)speechSynthesizer:(AVSpeechSynthesizer *)synthesizer didCancelSpeechUtterance:(AVSpeechUtterance *)utterance
{
    (void)synthesizer;
    [self completeUtterance:utterance];
}

@end

static HCTTSDelegate *s_delegate = nil;

static AVSpeechSynthesizer *GetSynthesizer(void)
{
    if (s_synthesizer == nil)
    {
        s_synthesizer = [[AVSpeechSynthesizer alloc] init];
        s_delegate = [[HCTTSDelegate alloc] init];
        s_synthesizer.delegate = s_delegate;
    }
    return s_synthesizer;
}

extern "C" void _HablaConmigo_TTSSetCallback(HCTTSCompletionCallback callback)
{
    s_completionCallback = callback;
}

extern "C" void _HablaConmigo_TTSSpeak(const char *text, const char *lang, int utteranceId)
{
    if (text == NULL || text[0] == '\0')
    {
        if (s_completionCallback != NULL && utteranceId > 0)
        {
            s_completionCallback(utteranceId);
        }
        return;
    }

    NSString *message = [NSString stringWithUTF8String:text];
    if (message.length == 0)
    {
        if (s_completionCallback != NULL && utteranceId > 0)
        {
            s_completionCallback(utteranceId);
        }
        return;
    }

    NSString *languageTag = (lang != NULL && lang[0] != '\0')
        ? [NSString stringWithUTF8String:lang]
        : @"es-MX";

    dispatch_async(dispatch_get_main_queue(), ^{
        AVSpeechSynthesizer *synth = GetSynthesizer();

        // Clear active tracking before stopping the previous utterance so its cancel callback
        // cannot falsely complete the new utterance.
        s_activeUtterance = nil;
        s_activeUtteranceId = 0;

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

        s_activeUtterance = utterance;
        s_activeUtteranceId = utteranceId;
        [synth speakUtterance:utterance];
    });
}

extern "C" void _HablaConmigo_TTSStop(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        s_activeUtterance = nil;
        s_activeUtteranceId = 0;

        if (s_synthesizer != nil && s_synthesizer.isSpeaking)
        {
            [s_synthesizer stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        }
    });
}
