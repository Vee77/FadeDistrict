#import <UIKit/UIKit.h>

extern "C" void FDImpact(float intensity)
{
    static UIImpactFeedbackGenerator *generator = nil;
    if (generator == nil) generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [generator impactOccurredWithIntensity:intensity];
    [generator prepare];
}
