#pragma once

#include "rdk/discovery.h"
#include "rdk/plugins.h"

namespace rdk {

// Console adapters provide rendering, controller input, secure configuration, and application launch.
// This core never assumes an undocumented dashboard, Guide-interception, or title-launch API.
class IApplicationLauncher {
public:
    virtual ~IApplicationLauncher() {}
    virtual LaunchState launch(const LibraryEntry& entry, std::string* detail) = 0;
};

class Runtime {
public:
    Runtime(const DiscoveryService& discovery, ILibraryCache& cache, PluginRegistry& plugins)
        : discovery_(discovery), cache_(cache), plugins_(plugins) {}
    ScanReport refresh_library(const IStorageProvider& storage, const DiscoveryOptions& options);
    const std::vector<LibraryEntry>& library() const { return library_; }
    bool initialize_plugins(std::vector<std::string>* errors);
private:
    const DiscoveryService& discovery_;
    ILibraryCache& cache_;
    PluginRegistry& plugins_;
    std::vector<LibraryEntry> library_;
};

} // namespace rdk
