# This title is configured directly with xenosworks/xsdk's cmake/xsdk.cmake.
# Example: cmake -S native/xbox360 -B build/xbox360 -G Ninja -DCMAKE_TOOLCHAIN_FILE=/path/to/xsdk/cmake/xsdk.cmake
cmake_minimum_required(VERSION 3.25)
project(rdk_reloaded_xex C)

add_executable(rdk_reloaded_xex main.c rdk_renderer.c xsdk_discovery.c xsdk_launcher.c xsdk_preferences.c)
set_target_properties(rdk_reloaded_xex PROPERTIES C_STANDARD 17 C_EXTENSIONS ON)
target_compile_options(rdk_reloaded_xex PRIVATE -Wall -Wextra -Werror)

# RDKR is a project-local development title ID, not an official Microsoft allocation.
xsdk_add_xex(rdk_reloaded_xex TITLE_ID 0x52444B52 NAME "RDK Reloaded" VERSION 0.1.0.0)
