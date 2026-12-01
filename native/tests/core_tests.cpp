#include "rdk/discovery.h"
#include "rdk/metadata.h"
#include "rdk/runtime.h"

#include <cassert>
#include <map>

namespace {
class FakeStorage : public rdk::IStorageProvider {
public:
    std::vector<rdk::StorageRoot> roots() const override {
        return std::vector<rdk::StorageRoot>(1, rdk::StorageRoot{"usb0", "USB", "/usb0", true});
    }
    bool enumerate_files(const rdk::StorageRoot&, std::vector<rdk::FileRecord>* files, std::string*) const override {
        files->push_back(rdk::FileRecord{"/usb0/Games/Alpha/default.xex", 16});
        files->push_back(rdk::FileRecord{"/usb0/Games/Alpha/DEFAULT.XEX", 16});
        files->push_back(rdk::FileRecord{"/usb0/readme.txt", 5});
        return true;
    }
    bool read_prefix(const std::string& path, uint8_t* buffer, size_t, size_t* bytes, std::string*) const override {
        if (path.find("xex") == std::string::npos && path.find("XEX") == std::string::npos) return false;
        buffer[0] = 'X'; buffer[1] = 'E'; buffer[2] = 'X'; buffer[3] = '2'; *bytes = 4; return true;
    }
};
}

int main() {
    FakeStorage storage;
    rdk::XexInspector inspector;
    rdk::DiscoveryService discovery(inspector);
    rdk::InMemoryLibraryCache cache;
    std::vector<rdk::LibraryEntry> entries;
    const rdk::ScanReport report = discovery.scan(storage, rdk::DiscoveryOptions(), &cache, &entries);
    assert(report.roots_scanned == 1);
    assert(report.executable_candidates == 2);
    assert(report.duplicates_ignored == 1);
    assert(entries.size() == 1);
    assert(cache.load().size() == 1);

    rdk::DiscoveryOptions configured;
    configured.scan_all_roots = false;
    configured.configured_locations.push_back("/usb0/Games");
    entries.clear();
    const rdk::ScanReport configured_report = discovery.scan(storage, configured, 0, &entries);
    assert(configured_report.executable_candidates == 2);
    assert(entries.size() == 1);

    rdk::InMemoryMetadataStore metadata_store;
    rdk::MetadataPipeline metadata_pipeline;
    const rdk::MetadataRecord missing = metadata_pipeline.associate(entries[0], metadata_store);
    assert(missing.state == rdk::MetadataState::Missing);
    rdk::MetadataRecord verified = missing;
    verified.display_title = "Alpha";
    verified.cover_path = "/usb0/covers/alpha.png";
    verified.state = rdk::MetadataState::Verified;
    assert(metadata_store.put(verified, 0));
    assert(metadata_pipeline.associate(entries[0], metadata_store).display_title == "Alpha");
    return 0;
}
