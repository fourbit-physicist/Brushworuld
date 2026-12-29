import Foundation
import SoundAnalysis
import AVFoundation
// Hear.swift: asks the listener built into macOS what each file sounds like. Nothing leaves the Mac.
final class Ear: NSObject, SNResultsObserving {
    var best: [String: Double] = [:]; var windows = 0
    func request(_ request: SNRequest, didProduce result: SNResult) {
        guard let r = result as? SNClassificationResult else { return }
        windows += 1
        for c in r.classifications.prefix(12) { best[c.identifier] = max(best[c.identifier] ?? 0, c.confidence) }
    }
    func request(_ request: SNRequest, didFailWithError error: Error) { print("failed", error) }
}
for path in CommandLine.arguments.dropFirst() {
    do {
        let a = try SNAudioFileAnalyzer(url: URL(fileURLWithPath: path))
        let q = try SNClassifySoundRequest(classifierIdentifier: .version1)
        q.overlapFactor = 0.5
        let ear = Ear(); try a.add(q, withObserver: ear); a.analyze()
        let top = ear.best.sorted { $0.value > $1.value }.prefix(6).map { "\($0.key) \(Int($0.value * 100))%" }.joined(separator: ", ")
        print((path as NSString).lastPathComponent.padding(toLength: 18, withPad: " ", startingAt: 0), top)
    } catch { print(path, error) }
}
