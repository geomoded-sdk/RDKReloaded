#pragma once

#include <string>
#include <vector>

namespace rdk {

class IPluginService {
public:
    virtual ~IPluginService() {}
    virtual std::string id() const = 0;
    virtual std::string display_name() const = 0;
    virtual bool initialize(std::string* error) = 0;
    virtual void shutdown() = 0;
};

class PluginRegistry {
public:
    bool register_service(IPluginService* service, std::string* error);
    bool initialize_all(std::vector<std::string>* errors);
    void shutdown_all();
private:
    std::vector<IPluginService*> services_;
};

} // namespace rdk
