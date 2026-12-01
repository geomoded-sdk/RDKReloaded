#pragma once

#include "rdk/library.h"
#include "rdk/storage.h"
#include "rdk/xex_inspector.h"

namespace rdk {

struct DiscoveryOptions {
    bool scan_all_roots;
    std::vector<std::string> configured_locations;
    DiscoveryOptions() : scan_all_roots(true) {}
};

class DiscoveryService {
public:
    explicit DiscoveryService(const XexInspector& inspector) : inspector_(inspector) {}
    ScanReport scan(const IStorageProvider& storage, const DiscoveryOptions& options, ILibraryCache* cache, std::vector<LibraryEntry>* entries) const;
    static std::string stable_id_for_path(const std::string& path);
private:
    const XexInspector& inspector_;
};

} // namespace rdk
